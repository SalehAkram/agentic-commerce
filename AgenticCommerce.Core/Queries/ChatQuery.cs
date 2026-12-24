
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Contracts.AI;
using MediatR;

namespace AgenticCommerce.Core.Queries;

public sealed record ChatQuery(
    string Prompt,
    Guid? ConversationId,
    ToolExecutionContext Context) : IRequest<ChatResult>;

