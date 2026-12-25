using System.Text.Json;
using AgenticCommerce.Core.Commands;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;
using AgenticCommerce.Core.Queries;
using AgenticCommerce.Core.Tests.TestSupport;
using Moq;
using Xunit;
using static AgenticCommerce.Core.Tests.TestSupport.OrchestratorScenario;

namespace AgenticCommerce.Core.Tests.AI;

public sealed class AgentOrchestratorTests
{
    private readonly OrchestratorScenario _scenario = new();
    private CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Too expensive. Show me cheaper ones.", ChatIntent.Shopping, false)]
    [InlineData("Too expensive. Not interested. Thanks for your help.", ChatIntent.GeneralConversation, false)]
    [InlineData("Thanks, add the trainers.", ChatIntent.Shopping, true)]
    [InlineData("Thanks, goodbye.", ChatIntent.GeneralConversation, false)]
    public async Task FollowUp_UsesLatestIntent_WhilePreservingShoppingHistory(
        string prompt, ChatIntent intent, bool addsItem)
    {
        var conversation = _scenario.ExistingConversation();
        _scenario.IntentClassifier.Setup(classifier => classifier.ClassifyAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<ModelMessage>, CancellationToken>((messages, _) =>
            {
                Assert.Equal(prompt, messages.Last().Content);
                Assert.Contains(messages, message =>
                    message.Role == "tool" && message.ToolName == "search_products");
            })
            .ReturnsAsync(intent);

        const string acknowledgement = "You're welcome! Let me know if you'd like help another time.";
        if (intent == ChatIntent.GeneralConversation)
        {
            _scenario.ReplyWith(new ModelReply(acknowledgement));
        }
        else if (addsItem)
        {
            _scenario.ReplyWith(ToolReply(AddCall()));
        }
        else
        {
            _scenario.ReplyWith(ToolReply(SearchCall()), new ModelReply("Search complete."));
        }

        var result = await _scenario.Orchestrator.RunAsync(
            prompt, conversation.Id, _scenario.Context, CancellationToken);

        Assert.Equal(conversation.Id, result.ConversationId);
        if (intent == ChatIntent.GeneralConversation)
        {
            Assert.Equal(acknowledgement, result.Content);
            Assert.Empty(Assert.Single(_scenario.Inferences).Tools);
            Assert.Null(result.Basket);
            _scenario.Sender.VerifyNoOtherCalls();
        }
        else if (addsItem)
        {
            Assert.Same(_scenario.BasketResult, result.Basket);
            _scenario.Sender.Verify(sender => sender.Send(
                It.IsAny<AddBasketItemCommand>(), CancellationToken), Times.Once);
        }
        else
        {
            Assert.Null(result.Basket);
            _scenario.Sender.Verify(sender => sender.Send(
                It.IsAny<GetProductsQuery>(), CancellationToken), Times.Once);
            _scenario.Sender.Verify(sender => sender.Send(
                It.IsAny<AddBasketItemCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(CancellationToken), Times.Once);
    }

    [Theory]
    [InlineData("Hello", "Hello! How can I help you today?")]
    [InlineData("What is your name?", "I'm the AgenticCommerce shopping assistant.")]
    [InlineData("What is a shopping basket?", "A shopping basket holds the products you select before checkout.")]
    public async Task ConversationalPrompt_PreservesDirectReply_WithoutExecutingTools(
        string prompt, string answer)
    {
        _scenario.IntentClassifier.Setup(classifier => classifier.ClassifyAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ChatIntent.GeneralConversation);
        _scenario.ReplyWith(new ModelReply(answer));

        var result = await _scenario.Orchestrator.RunAsync(
            prompt, null, _scenario.Context, CancellationToken);

        Assert.Equal(answer, result.Content);
        Assert.Null(result.Basket);
        Assert.Single(_scenario.Inferences);
        Assert.Empty(_scenario.Inferences[0].Tools);
        _scenario.Sender.VerifyNoOtherCalls();
        var saved = _scenario.Conversations[result.ConversationId].Messages.ToArray();
        Assert.Equal(new[] { "user", "assistant" }, saved.Select(message => message.Role));
        Assert.Equal(prompt, saved[0].Content);
        Assert.Equal(answer, saved[1].Content);
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(CancellationToken), Times.Once);
    }

    [Fact]
    public async Task SearchAndAdd_OffersWriteOnlyAfterLookup_AndConfirmsCommandResult()
    {
        _scenario.ReplyWith(ToolReply(SearchCall()), ToolReply(AddCall()));

        var result = await _scenario.Orchestrator.RunAsync(
            "Find shoes under £100 and add one.", null, _scenario.Context, CancellationToken);

        Assert.Equal(2, _scenario.Inferences.Count);
        Assert.Equal("search_products", Assert.Single(_scenario.Inferences[0].Tools).Name);
        Assert.Contains(_scenario.Inferences[1].Tools, tool => tool.Name == "add_basket_item");
        var toolMessage = Assert.Single(_scenario.Inferences[1].Messages, message => message.Role == "tool");
        Assert.Equal("search_products", toolMessage.ToolName);
        Assert.Equal(1, JsonSerializer.Deserialize<GetProductsResult>(toolMessage.Content)!.Items[0].Id);

        Assert.Same(_scenario.BasketResult, result.Basket);
        Assert.Equal(
            "Basket update confirmed. Basket quantities recorded for this operation:\n\n- **Everyday Trainers** — quantity 1",
            result.Content);
        _scenario.Sender.Verify(sender => sender.Send(
            It.Is<AddBasketItemCommand>(command =>
                command.CustomerId == _scenario.Context.CustomerId &&
                command.IdempotencyKey == _scenario.Context.IdempotencyKey &&
                command.ProductId == 1 && command.Quantity == 1),
            CancellationToken), Times.Once);
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(CancellationToken), Times.Once);
    }

    [Fact]
    public async Task SearchOnly_FormatsCatalogueData_AndMakesNoBasketCommand()
    {
        _scenario.ReplyWith(
            ToolReply(SearchCall()),
            new ModelReply("Your basket now contains 20 Running Shoes."));

        var result = await _scenario.Orchestrator.RunAsync(
            "Find shoes under £100.", null, _scenario.Context, CancellationToken);

        Assert.Null(result.Basket);
        Assert.Equal(
            "I found 1 matching product (page 1):\n\n- **Everyday Trainers** (ID: 1) — £59.99, 13 in stock\n\nYour basket hasn't been changed. Tell me which product to add.",
            result.Content);
        _scenario.Sender.Verify(sender => sender.Send(
            It.IsAny<AddBasketItemCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EmptySearch_ReturnsNoMatches_AndKeepsWritesUnavailable()
    {
        _scenario.Sender.Setup(sender => sender.Send(It.IsAny<GetProductsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetProductsResult([], 1, 20, 0));
        _scenario.ReplyWith(ToolReply(SearchCall()), new ModelReply("No products."));

        var result = await _scenario.Orchestrator.RunAsync(
            "Find shoes.", null, _scenario.Context, CancellationToken);

        Assert.Equal("I found no matching products. Your basket hasn't been changed.", result.Content);
        Assert.All(_scenario.Inferences, inference =>
            Assert.DoesNotContain(inference.Tools, tool => tool.Name == "add_basket_item"));
        _scenario.Sender.Verify(sender => sender.Send(
            It.IsAny<AddBasketItemCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UnexecutedSuccessClaim_ReturnsClarification_AndSavesNoToolResult()
    {
        _scenario.ReplyWith(
            new ModelReply("Added one to your basket."),
            new ModelReply("Your basket now contains one pair."));

        var result = await _scenario.Orchestrator.RunAsync(
            "Add one Everyday Trainers.", null, _scenario.Context, CancellationToken);

        Assert.Equal(2, _scenario.Inferences.Count);
        Assert.Null(result.Basket);
        Assert.Equal(
            "I haven't changed your basket. Please name the product you want, or ask me to search for it.",
            result.Content);
        _scenario.Sender.VerifyNoOtherCalls();
        var conversation = _scenario.Conversations[result.ConversationId];
        Assert.Equal(new[] { "user", "assistant" }, conversation.Messages.Select(message => message.Role));
        Assert.DoesNotContain(conversation.Messages, message => message.Role == "system");
    }

    [Fact]
    public async Task RepeatedSearches_StopAtFourModelCalls_WithNoToolsOnFinalCall()
    {
        _scenario.ReplyWith(
            ToolReply(SearchCall()),
            ToolReply(SearchCall()),
            ToolReply(SearchCall()),
            new ModelReply("Here are the results."));

        var result = await _scenario.Orchestrator.RunAsync(
            "Find shoes.", null, _scenario.Context, CancellationToken);

        Assert.Equal(4, _scenario.Inferences.Count);
        Assert.All(_scenario.Inferences.Take(3), inference => Assert.NotEmpty(inference.Tools));
        Assert.Empty(_scenario.Inferences[3].Tools);
        Assert.Null(result.Basket);
        _scenario.Sender.Verify(sender => sender.Send(
            It.IsAny<GetProductsQuery>(), CancellationToken), Times.Exactly(3));
    }

    [Fact]
    public async Task ToolCallOnFinalModelCall_FailsWithoutExecutingIt_OrSavingExchange()
    {
        _scenario.ReplyWith(
            ToolReply(SearchCall()),
            ToolReply(SearchCall()),
            ToolReply(SearchCall()),
            ToolReply(SearchCall()));

        await Assert.ThrowsAsync<ModelServiceException>(() => _scenario.Orchestrator.RunAsync(
            "Find shoes.", null, _scenario.Context, CancellationToken));

        Assert.Equal(4, _scenario.Inferences.Count);
        Assert.Empty(_scenario.Inferences[3].Tools);
        _scenario.Sender.Verify(sender => sender.Send(
            It.IsAny<GetProductsQuery>(), CancellationToken), Times.Exactly(3));
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.Empty(_scenario.Conversations);
    }

    [Fact]
    public async Task TwoWritesInOneBatch_RejectsEntireBatchBeforeAnyToolExecutes()
    {
        var conversation = _scenario.ExistingConversation();
        _scenario.ReplyWith(ToolReply(SearchCall(), AddCall(), AddCall(quantity: 2)));

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _scenario.Orchestrator.RunAsync(
                "Add two different quantities.", conversation.Id, _scenario.Context, CancellationToken));

        Assert.Contains("ToolCalls", exception.Errors.Keys);
        _scenario.Sender.VerifyNoOtherCalls();
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(4, conversation.Messages.Count);
    }

    [Theory]
    [InlineData("unknown-product")]
    [InlineData("invalid-json-shape")]
    public async Task InvalidAddition_ReturnsToolErrorToModel_ThenAllowsCorrectedCall(string failure)
    {
        var conversation = _scenario.ExistingConversation();
        var invalidCall = failure == "unknown-product"
            ? AddCall(productId: 456)
            : new ModelToolCall("add_basket_item", JsonSerializer.SerializeToElement(42));
        _scenario.ReplyWith(ToolReply(invalidCall), ToolReply(AddCall()));

        var result = await _scenario.Orchestrator.RunAsync(
            "Add one of those.", conversation.Id, _scenario.Context, CancellationToken);

        var error = _scenario.Inferences[1].Messages.Last();
        Assert.Equal("tool", error.Role);
        Assert.Equal("add_basket_item", error.ToolName);
        using var errorDocument = JsonDocument.Parse(error.Content);
        Assert.True(errorDocument.RootElement.TryGetProperty("Error", out _));
        if (failure == "unknown-product")
        {
            Assert.Contains("Use a product ID returned by search_products", error.Content);
        }

        Assert.Same(_scenario.BasketResult, result.Basket);
        _scenario.Sender.Verify(sender => sender.Send(
            It.Is<AddBasketItemCommand>(command => command.ProductId == 1),
            CancellationToken), Times.Once);
        _scenario.Sender.Verify(sender => sender.Send(
            It.Is<AddBasketItemCommand>(command => command.ProductId == 456),
            It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(2, _scenario.Inferences.Count);
    }

    [Fact]
    public async Task FollowUp_RehydratesStructuredHistory_AndAppendsOnlyNewExchange()
    {
        _scenario.ReplyWith(
            ToolReply(SearchCall()) with { Thinking = "test-thinking-metadata" },
            new ModelReply("Search complete."),
            ToolReply(AddCall()));
        var first = await _scenario.Orchestrator.RunAsync(
            "Find shoes.", null, _scenario.Context, CancellationToken);
        var conversation = _scenario.Conversations[first.ConversationId];
        var originalMessages = conversation.Messages.ToArray();

        var followUp = await _scenario.Orchestrator.RunAsync(
            "Add one of those.", first.ConversationId, _scenario.Context, CancellationToken);

        Assert.Equal(first.ConversationId, followUp.ConversationId);
        Assert.Same(_scenario.BasketResult, followUp.Basket);
        var replay = _scenario.Inferences[2].Messages;
        Assert.Equal(
            new[] { "system", "user", "assistant", "tool", "assistant", "user" },
            replay.Select(message => message.Role));
        Assert.Equal("test-thinking-metadata", replay[2].Thinking);
        Assert.Equal("search_products", Assert.Single(replay[2].ToolCalls).Name);
        Assert.Equal("shoes", replay[2].ToolCalls[0].Arguments.GetProperty("searchTerm").GetString());
        Assert.Equal("search_products", replay[3].ToolName);
        Assert.Equal(1, JsonSerializer.Deserialize<GetProductsResult>(replay[3].Content)!.Items[0].Id);

        var saved = conversation.Messages.OrderBy(message => message.SequenceNumber).ToArray();
        Assert.Equal(Enumerable.Range(1, 8), saved.Select(message => message.SequenceNumber));
        Assert.Equal(originalMessages, saved.Take(4));
        var savedCallsJson = Assert.IsType<string>(saved[5].ToolCallsJson);
        Assert.Equal("add_basket_item",
            Assert.Single(JsonSerializer.Deserialize<ModelToolCall[]>(savedCallsJson)!).Name);
        Assert.Equal("add_basket_item", saved[6].ToolName);
        Assert.Equal(1, JsonSerializer.Deserialize<BasketResult>(saved[6].Content)!.Items[0].ProductId);
        Assert.DoesNotContain(saved, message => message.Role == "system");
        _scenario.Repository.Verify(repository => repository.Add(It.IsAny<Conversation>()), Times.Once);
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(CancellationToken), Times.Exactly(2));
    }

    [Fact]
    public async Task LegacyConversationWithoutToolMetadata_SearchesBeforeAdding()
    {
        var conversation = new Conversation();
        conversation.AppendExchange("Find shoes.", "Everyday Trainers cost £59.99.");
        _scenario.Conversations.Add(conversation.Id, conversation);
        _scenario.ReplyWith(ToolReply(SearchCall()), ToolReply(AddCall()));

        var result = await _scenario.Orchestrator.RunAsync(
            "Add one of those.", conversation.Id, _scenario.Context, CancellationToken);

        Assert.Same(_scenario.BasketResult, result.Basket);
        Assert.Equal("search_products", Assert.Single(_scenario.Inferences[0].Tools).Name);
        Assert.Equal(
            new[] { "system", "user", "assistant", "user" },
            _scenario.Inferences[0].Messages.Select(message => message.Role));
        Assert.Equal(Enumerable.Range(1, 8), conversation.Messages.Select(message => message.SequenceNumber));
        _scenario.Repository.Verify(repository => repository.Add(It.IsAny<Conversation>()), Times.Never);
    }

    [Theory]
    [InlineData("unregistered_tool")]
    [InlineData("add_basket_item")]
    public async Task UnknownOrUnavailableTool_FailsBeforeExecution(string toolName)
    {
        var call = new ModelToolCall(toolName, JsonSerializer.SerializeToElement(new { productId = 1, quantity = 1 }));
        _scenario.ReplyWith(ToolReply(call));

        await Assert.ThrowsAsync<ModelServiceException>(() => _scenario.Orchestrator.RunAsync(
            "Add trainers.", null, _scenario.Context, CancellationToken));

        _scenario.Sender.VerifyNoOtherCalls();
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MissingConversation_FailsBeforeCallingModel()
    {
        await Assert.ThrowsAsync<ConversationNotFoundException>(() => _scenario.Orchestrator.RunAsync(
            "Continue.", Guid.NewGuid(), _scenario.Context, CancellationToken));

        Assert.Empty(_scenario.Inferences);
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ModelFailure_LeavesExistingHistoryUnchanged_AndDoesNotSave()
    {
        var conversation = _scenario.ExistingConversation();
        var originalMessages = conversation.Messages.ToArray();
        _scenario.ModelClient
            .Setup(client => client.InferAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(),
                It.IsAny<IReadOnlyList<ToolDefinition>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ModelServiceException(false));

        await Assert.ThrowsAsync<ModelServiceException>(() => _scenario.Orchestrator.RunAsync(
            "Add one.", conversation.Id, _scenario.Context, CancellationToken));

        Assert.Equal(originalMessages, conversation.Messages);
        _scenario.Sender.VerifyNoOtherCalls();
        _scenario.UnitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
