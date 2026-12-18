using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Queries;
using MediatR;

namespace AgenticCommerce.Core.QueryHandlers;

public sealed class ChatQueryHandler: IRequestHandler<ChatQuery, ModelReply>
{
    private readonly ILanguageModelClient _languageModelClient;
    public ChatQueryHandler(ILanguageModelClient languageModelClient)
    {
        _languageModelClient = languageModelClient;
    }
    public async Task<ModelReply> Handle(ChatQuery request, CancellationToken cancellationToken)
    {
        var modelReply = await _languageModelClient.InferAsync(request.Prompt, cancellationToken);
        return modelReply;
    }
}
