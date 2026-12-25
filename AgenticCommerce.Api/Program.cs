using AgenticCommerce.Infra;
using AgenticCommerce.Infra.AI;
using Microsoft.Extensions.Options;
using AgenticCommerce.Core.Behaviors;
using AgenticCommerce.Core.AI;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Validators;
using AgenticCommerce.Api.ExceptionHandlers;
using AgenticCommerce.Api.Extensions;
using AgenticCommerce.Core.Queries;
using AgenticCommerce.Core.Services;
using AgenticCommerce.Infra.Seeding;
using AgenticCommerce.Core.Commands;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddTransient<IRequestValidator<ChatQuery>, ChatQueryValidator>();
builder.Services.AddExceptionHandler<ModelServiceExceptionHandler>();
builder.Services.AddAgentTools();
builder.Services.AddScoped<AgentOrchestrator>();
builder.Services.AddTransient<ConversationMessageMapper>();
builder.Services.AddTransient<ShoppingResponseFormatter>();
builder.Services.AddTransient<IChatIntentClassifier, ChatIntentClassifier>();
builder.Services.AddScoped<IConversationHandler, GeneralConversationHandler>();
builder.Services.AddScoped<IConversationHandler, ShoppingConversationHandler>();
builder.Services.AddScoped<ConversationHandlerResolver>();
builder.Services.AddOptions<OllamaOptions>()
    .Bind(builder.Configuration.GetSection(OllamaOptions.SectionName))
    .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
        "Ollama:BaseUrl must be an absolute HTTP or HTTPS URL.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Model), "Ollama:Model is required.")
    .Validate(options => options.TimeoutSeconds > 0, "Ollama:TimeoutSeconds must be positive.")
    .ValidateOnStart();
builder.Services.AddHttpClient<ILanguageModelClient, OllamaLanguageModelClient>((provider, client) =>
{ 
    var options = provider.GetRequiredService<IOptions<OllamaOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});
builder.Services.AddSingleton(provider => provider.GetRequiredService<IOptions<OllamaOptions>>().Value);
builder.Services.AddTransient<IRequestValidator<CheckoutBasketCommand>, CheckoutBasketCommandValidator>();
builder.Services.AddTransient<BasketResultMapper>();
builder.Services.AddTransient<IRequestValidator<GetBasketQuery>, GetBasketQueryValidator>();
builder.Services.AddTransient<IRequestValidator<GetProductsQuery>, GetProductsQueryValidator>();
builder.Services.AddTransient<IRequestValidator<GetProductByIdQuery>, GetProductByIdQueryValidator>();
builder.Services.AddTransient<IRequestValidator<AddBasketItemCommand>, AddBasketItemCommandValidator>();
builder.Services.AddTransient<IRequestValidator<ChangeBasketItemQuantityCommand>, ChangeBasketItemQuantityCommandValidator>();
builder.Services.AddTransient<IRequestValidator<RemoveBasketItemCommand>,RemoveBasketItemCommandValidator>();
builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssemblyContaining<GetProductsQuery>();
    configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RequestValidationExceptionHandler>();
builder.Services.AddExceptionHandler<IdempotencyConflictExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyConflictExceptionHandler>();
builder.Services.AddExceptionHandler<DomainRuleExceptionHandler>();
builder.Services.AddExceptionHandler<ResourceNotFoundExceptionHandler>();
builder.Services.AddSqlServer(builder.Configuration);
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
    options.AddSchemaTransformer((schema, context, cancellationToken) =>
    {
        // Route IDs are integers; avoid a numeric/string union that Swagger UI cannot validate reliably.
        if (context.JsonTypeInfo.Type == typeof(int))
        {
            schema.Type = Microsoft.OpenApi.JsonSchemaType.Integer;
            schema.Pattern = null;
        }
        return Task.CompletedTask;
    }));

var app = builder.Build();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<AgenticCommerceDbContext>();
    await ProductSeeder.SeedAsync(context);
    await CustomerSeeder.SeedAsync(context);

    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("../openapi/v1.json", "AgenticCommerce API v1"));
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
