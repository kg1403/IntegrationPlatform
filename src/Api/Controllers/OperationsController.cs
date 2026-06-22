using Api.Contracts;
using Application.Domain;
using Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>REST contract for integration operations (sync + async register/poll/cancel).</summary>
[ApiController]
[Route("api/operations")]
[Produces("application/json")]
public sealed class OperationsController(OperationService service) : ControllerBase
{
    /// <summary>Runs an operation synchronously and returns its result inline.</summary>
    [HttpPost("sync")]
    [ProducesResponseType(typeof(OperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExecuteSync(
        [FromBody] SyncOperationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var op = await service.ExecuteSyncAsync(request.Type, request.Payload, cancellationToken);
            return Ok(OperationResponse.From(op));
        }
        catch (UnsupportedOperationTypeException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>Registers an operation for background execution.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OperationResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterOperationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var op = await service.RegisterAsync(request.Type, request.Payload, cancellationToken);
            return AcceptedAtAction(
                nameof(GetById), new { id = op.Id }, OperationResponse.From(op));
        }
        catch (UnsupportedOperationTypeException ex)
        {
            return Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>Returns the current status and result of an operation.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var op = await service.GetAsync(id, cancellationToken);
        return op is null ? NotFound() : Ok(OperationResponse.From(op));
    }

    /// <summary>Returns operation history with optional filters and paging.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OperationSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(
        [FromQuery] OperationHistoryQuery query, CancellationToken cancellationToken)
    {
        var ops = await service.GetHistoryAsync(
            query.Status, query.Type, query.Skip, query.Take, cancellationToken);
        return Ok(ops.Select(OperationSummaryResponse.From).ToList());
    }

    /// <summary>Cancels a pending or in-flight operation.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(OperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var outcome = await service.CancelAsync(id, cancellationToken);
        return outcome switch
        {
            CancelOutcome.NotFound => NotFound(),
            CancelOutcome.AlreadyTerminal => Conflict(
                new ProblemDetails { Title = "Operation already in a terminal state." }),
            _ => Ok()
        };
    }
}
