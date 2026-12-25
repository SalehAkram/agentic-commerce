using AgenticCommerce.Core.AI;
using AgenticCommerce.Core.Contracts.AI;
using Moq;
using Xunit;

namespace AgenticCommerce.Core.Tests.AI;

public sealed class ConversationHandlerResolverTests
{
    [Theory]
    [InlineData(ChatIntent.GeneralConversation)]
    [InlineData(ChatIntent.Shopping)]
    public void Get_ReturnsHandlerRegisteredForIntent(ChatIntent intent)
    {
        var general = new Mock<IConversationHandler>();
        general.SetupGet(handler => handler.Intent).Returns(ChatIntent.GeneralConversation);
        var shopping = new Mock<IConversationHandler>();
        shopping.SetupGet(handler => handler.Intent).Returns(ChatIntent.Shopping);
        var resolver = new ConversationHandlerResolver([general.Object, shopping.Object]);

        var selected = resolver.Get(intent);

        var expected = intent == ChatIntent.GeneralConversation ? general.Object : shopping.Object;
        Assert.Same(expected, selected);
    }

    [Fact]
    public void Get_ThrowsWhenIntentHasNoRegisteredHandler()
    {
        var resolver = new ConversationHandlerResolver([]);

        Assert.Throws<InvalidOperationException>(() => resolver.Get(ChatIntent.Shopping));
    }

    [Fact]
    public void Constructor_RejectsDuplicateIntentRegistrations()
    {
        var first = new Mock<IConversationHandler>();
        first.SetupGet(handler => handler.Intent).Returns(ChatIntent.Shopping);
        var second = new Mock<IConversationHandler>();
        second.SetupGet(handler => handler.Intent).Returns(ChatIntent.Shopping);

        Assert.Throws<ArgumentException>(() =>
            new ConversationHandlerResolver([first.Object, second.Object]));
    }
}
