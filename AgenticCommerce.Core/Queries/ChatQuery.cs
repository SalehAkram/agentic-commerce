
using AgenticCommerce.Core.Dtos;
using MediatR;

namespace AgenticCommerce.Core.Queries;

public sealed record ChatQuery(string Prompt, Guid? ConversationId = null) : IRequest<ChatResult>;

