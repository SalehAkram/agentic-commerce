using System.Text.Json;
using AgenticCommerce.Core.AI;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using Moq;
using Xunit;

namespace AgenticCommerce.Core.Tests.AI;

public sealed class ChatIntentClassifierTests
{
    [Theory]
    [InlineData("{\"intent\":\"GeneralConversation\"}", ChatIntent.GeneralConversation)]
    [InlineData("{\"intent\":\"Shopping\"}", ChatIntent.Shopping)]
    [InlineData("I'm not sure.", ChatIntent.Shopping)]
    [InlineData("{}", ChatIntent.Shopping)]
    [InlineData("null", ChatIntent.Shopping)]
    [InlineData("[]", ChatIntent.Shopping)]
    [InlineData("{\"intent\":42}", ChatIntent.Shopping)]
    [InlineData("{\"intent\":\"Unknown\"}", ChatIntent.Shopping)]
    public async Task ClassifyAsync_ParsesSupportedIntent_AndDefaultsToShopping(
        string content, ChatIntent expected)
    {
        var client = new Mock<ILanguageModelClient>(MockBehavior.Strict);
        client.Setup(model => model.InferAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(),
                It.IsAny<IReadOnlyList<ToolDefinition>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReply(content));

        var classifier = new ChatIntentClassifier(client.Object);
        var result = await classifier.ClassifyAsync(
            [new ModelMessage("user", "Hello")], TestContext.Current.CancellationToken);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task ClassifyAsync_UsesItsOwnInstructions_AndPreservesFollowUpHistory()
    {
        var history = new ModelMessage[]
        {
            new("system", "Original shopping instructions"),
            new("user", "Find shoes."),
            new("assistant", "") { ToolCalls = [
                new ModelToolCall("search_products", JsonSerializer.SerializeToElement(new { searchTerm = "shoes" }))
            ] },
            new("tool", "{\"Items\":[{\"Id\":1,\"Name\":\"Everyday Trainers\"}]}") { ToolName = "search_products" },
            new("assistant", "Everyday Trainers are available."),
            new("user", "Hello, add one of those.")
        };
        IReadOnlyList<ModelMessage>? captured = null;
        var client = new Mock<ILanguageModelClient>(MockBehavior.Strict);
        client.Setup(model => model.InferAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(),
                It.Is<IReadOnlyList<ToolDefinition>>(tools => tools.Count == 0),
                TestContext.Current.CancellationToken))
            .Callback<IReadOnlyList<ModelMessage>, IReadOnlyList<ToolDefinition>, CancellationToken>(
                (messages, _, _) => captured = messages.ToArray())
            .ReturnsAsync(new ModelReply("{\"intent\":\"Shopping\"}"));

        var result = await new ChatIntentClassifier(client.Object).ClassifyAsync(
            history, TestContext.Current.CancellationToken);

        Assert.Equal(ChatIntent.Shopping, result);
        Assert.NotNull(captured);
        Assert.Equal("system", captured[0].Role);
        Assert.NotEqual(history[0].Content, captured[0].Content);
        Assert.Single(captured, message => message.Role == "system");
        Assert.Equal(history.Skip(1), captured.Skip(1));
        Assert.Equal("Original shopping instructions", history[0].Content);
    }

    [Fact]
    public async Task ClassifyAsync_ToolCallsOverrideConversationalClassification()
    {
        var client = new Mock<ILanguageModelClient>(MockBehavior.Strict);
        client.Setup(model => model.InferAsync(
                It.IsAny<IReadOnlyList<ModelMessage>>(),
                It.IsAny<IReadOnlyList<ToolDefinition>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelReply("{\"intent\":\"GeneralConversation\"}")
            {
                ToolCalls = [new ModelToolCall("add_basket_item",
                    JsonSerializer.SerializeToElement(new { productId = 1, quantity = 1 }))]
            });

        var result = await new ChatIntentClassifier(client.Object).ClassifyAsync(
            [new ModelMessage("user", "Add one.")], TestContext.Current.CancellationToken);

        Assert.Equal(ChatIntent.Shopping, result);
    }
}
