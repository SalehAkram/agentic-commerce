using System.Text.Json;
using AgenticCommerce.Core.AI;
using AgenticCommerce.Core.AI.Tools;
using AgenticCommerce.Core.Commands;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Queries;
using MediatR;
using Moq;

namespace AgenticCommerce.Core.Tests.TestSupport;

internal sealed class OrchestratorScenario
{
    private readonly Queue<ModelReply> _replies = new();

    public Mock<ILanguageModelClient> ModelClient { get; } = new(MockBehavior.Strict);
    public Mock<IChatIntentClassifier> IntentClassifier { get; } = new(MockBehavior.Strict);
    public Mock<ISender> Sender { get; } = new(MockBehavior.Strict);
    public Mock<IConversationRepository> Repository { get; } = new(MockBehavior.Strict);
    public Mock<IUnitOfWork> UnitOfWork { get; } = new(MockBehavior.Strict);
    public Dictionary<Guid, Conversation> Conversations { get; } = [];
    public List<InferenceCall> Inferences { get; } = [];
    public ToolExecutionContext Context { get; } = new(Guid.NewGuid(), Guid.NewGuid());
    public GetProductsResult SearchResult { get; } = new(
        [new ProductSummary(1, "Everyday Trainers", "Lightweight casual shoes.", 59.99m, 13)],
        1, 20, 1);

    public BasketResult BasketResult { get; }
    public AgentOrchestrator Orchestrator { get; }

    public OrchestratorScenario()
    {
        IntentClassifier.Setup(classifier => classifier.ClassifyAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ChatIntent.Shopping);
        BasketResult = new BasketResult(
            4, Context.CustomerId, BasketStatus.Active, DateTime.UtcNow,
            [new BasketItemResult(1, 1) { Name = "Everyday Trainers", UnitPrice = 59.99m }]);

        ModelClient
            .Setup(client => client.InferAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(),
                It.IsAny<IReadOnlyList<ToolDefinition>>(),
                It.IsAny<CancellationToken>()))
            .Returns((
                IReadOnlyList<ModelMessage> messages,
                IReadOnlyList<ToolDefinition> tools,
                CancellationToken cancellationToken) =>
            {
                // Snapshot the lists before the orchestrator appends another tool exchange.
                Inferences.Add(new InferenceCall(messages.ToArray(), tools.ToArray(), cancellationToken));
                if (_replies.Count == 0)
                {
                    throw new InvalidOperationException("The orchestrator made an unexpected model call.");
                }

                return Task.FromResult(_replies.Dequeue());
            });

        Sender.Setup(sender => sender.Send(It.IsAny<GetProductsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SearchResult);
        Sender.Setup(sender => sender.Send(It.IsAny<AddBasketItemCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(BasketResult);

        Repository.Setup(repository => repository.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Guid id, CancellationToken _) =>
                Task.FromResult(Conversations.GetValueOrDefault(id)));
        Repository.Setup(repository => repository.Add(It.IsAny<Conversation>()))
            .Callback<Conversation>(conversation => Conversations.Add(conversation.Id, conversation));

        UnitOfWork.SetupGet(unit => unit.ConversationRepository).Returns(Repository.Object);
        UnitOfWork.Setup(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var registry = new ToolRegistry([
            new SearchProductsAdapter(Sender.Object),
            new AddBasketItemAdapter(Sender.Object)
        ]);
        var handlers = new ConversationHandlerResolver([
            new GeneralConversationHandler(ModelClient.Object),
            new ShoppingConversationHandler(ModelClient.Object, registry, new ShoppingResponseFormatter())
        ]);
        Orchestrator = new AgentOrchestrator(
            UnitOfWork.Object, new ConversationMessageMapper(), IntentClassifier.Object, handlers);
    }

    public void ReplyWith(params ModelReply[] replies)
    {
        foreach (var reply in replies)
        {
            _replies.Enqueue(reply);
        }
    }

    public Conversation ExistingConversation()
    {
        var conversation = new Conversation();
        conversation.AppendExchange([
            new ConversationMessageContent("user", "Find shoes under £100."),
            new ConversationMessageContent(
                "assistant", string.Empty,
                JsonSerializer.Serialize(new[] { SearchCall() }),
                Thinking: "test-thinking-metadata"),
            new ConversationMessageContent(
                "tool", JsonSerializer.Serialize(SearchResult), ToolName: "search_products"),
            new ConversationMessageContent("assistant", "Everyday Trainers cost £59.99.")
        ]);
        Conversations.Add(conversation.Id, conversation);
        return conversation;
    }

    public static ModelToolCall SearchCall()
    {
        return new ModelToolCall("search_products",
            JsonSerializer.SerializeToElement(new { searchTerm = "shoes", maxPrice = 100 }));
    }

    public static ModelToolCall AddCall(int productId = 1, int quantity = 1)
    {
        return new ModelToolCall("add_basket_item",
            JsonSerializer.SerializeToElement(new { productId, quantity }));
    }

    public static ModelReply ToolReply(params ModelToolCall[] calls)
    {
        return new ModelReply(string.Empty) { ToolCalls = calls };
    }
}

internal sealed record InferenceCall(
    IReadOnlyList<ModelMessage> Messages,
    IReadOnlyList<ToolDefinition> Tools,
    CancellationToken CancellationToken);
