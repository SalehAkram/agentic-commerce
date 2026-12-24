using AgenticCommerce.Core.AI.Tools;
using AgenticCommerce.Core.Contracts.AI;

namespace AgenticCommerce.Api.Extensions;

public static class AgentToolServiceCollectionExtensions
{
    public static IServiceCollection AddAgentTools(this IServiceCollection services)
    {
        services.AddScoped<IToolAdapter, SearchProductsAdapter>();
        services.AddScoped<IToolAdapter, AddBasketItemAdapter>();
        services.AddScoped<ToolRegistry>();

        return services;
    }
}
