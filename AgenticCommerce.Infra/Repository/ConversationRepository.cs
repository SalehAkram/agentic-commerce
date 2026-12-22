using System.Linq.Expressions;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenticCommerce.Infra.Repository;

public sealed class ConversationRepository(AgenticCommerceDbContext context)
    : IConversationRepository
{
    public void Add(Conversation entity)
    {
        context.Conversations.Add(entity);
    }

    public void Remove(Conversation entity)
    {
        context.Conversations.Remove(entity);
    }

    public Task<Conversation?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        return FindByAsync(conversation => conversation.Id == id, cancellationToken);
    }

    public Task<Conversation?> FindByAsync(Expression<Func<Conversation, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return context.Conversations
            .Include(conversation => conversation.Messages)
            .SingleOrDefaultAsync(predicate, cancellationToken);
    }
}
