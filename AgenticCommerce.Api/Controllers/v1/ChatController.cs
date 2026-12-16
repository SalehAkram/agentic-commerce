using AgenticCommerce.Api.Dtos.v1.Requests;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AgenticCommerce.Api.Controllers.v1;

[Route("api/v1/chat")]
[ApiController]
public class ChatController : ControllerBase
{
    private readonly ISender _sender;

    public ChatController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType<ModelReply>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<ModelReply>> Chat([FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new ChatQuery(request.Prompt), cancellationToken);
        return Ok(result);
    }
}
