using AgenticCommerce.Core.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Queries;
using MediatR;

namespace AgenticCommerce.Core.QueryHandlers;

public sealed class ChatQueryHandler : IRequestHandler<ChatQuery, ChatResult>
{
    private readonly AgentOrchestrator _orchestrator;
    public ChatQueryHandler(AgentOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }
    public Task<ChatResult> Handle(ChatQuery request, CancellationToken cancellationToken)
    {
        return _orchestrator.RunAsync(
            request.Prompt,
            request.ConversationId,
            request.Context,
            cancellationToken);
    }
}
