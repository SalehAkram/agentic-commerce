using AgenticCommerce.Core.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Queries;
using MediatR;

namespace AgenticCommerce.Core.QueryHandlers;

public sealed class ChatQueryHandler: IRequestHandler<ChatQuery, ModelReply>
{
    private readonly AgentOrchestrator _orchestrator;
    public ChatQueryHandler(AgentOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }
    public async Task<ModelReply> Handle(ChatQuery request, CancellationToken cancellationToken)
    {
        var modelReply = await _orchestrator.RunAsync(request.Prompt, cancellationToken);
        return modelReply;
    }
}
