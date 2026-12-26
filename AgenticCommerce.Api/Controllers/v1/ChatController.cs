using AgenticCommerce.Api.Dtos.v1.Requests;
using AgenticCommerce.Api.Dtos.v1.Responses;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Infra.Seeding;
using AgenticCommerce.Core.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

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
    [ProducesResponseType<ChatResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<ChatResponse>> Chat([FromBody] ChatRequest request,
        [FromHeader(Name = "Idempotency-Key"), Required] Guid? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var context = new ToolExecutionContext(
            CustomerSeeder.DevelopmentCustomerId,
            idempotencyKey!.Value);

        var result = await _sender.Send(
            new ChatQuery(request.Prompt, request.ConversationId, context),
            cancellationToken);
        return Ok(new ChatResponse(result.ConversationId, result.Content) { Basket = result.Basket });
    }
}
