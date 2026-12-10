using Microsoft.AspNetCore.Mvc;
using Wiremit.Transfers.Api.Contracts;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Api.Controllers;

[ApiController]
[Route("transfers")]
[Produces("application/json")]
public sealed class TransfersController(TransferService transfers) : ControllerBase
{
    /// <summary>Creates a PENDING transfer and returns it with 201.</summary>
    [HttpPost]
    [ProducesResponseType<TransferResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateTransferRequest request, CancellationToken ct)
    {
        if (request.CustomerId is null) ModelState.AddModelError("customerId", "customerId is required.");
        if (request.RecipientId is null) ModelState.AddModelError("recipientId", "recipientId is required.");
        if (request.Amount is null) ModelState.AddModelError("amount", "amount is required.");
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var result = await transfers.CreateAsync(request.CustomerId!.Value, request.RecipientId!.Value, request.Amount!.Value, ct);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(result.ErrorField!, result.ErrorMessage!);
            return ValidationProblem(detail: result.ErrorMessage, modelStateDictionary: ModelState);
        }

        var body = TransferResponse.From(result.Transfer!);
        return CreatedAtAction(nameof(GetById), new { id = body.Id }, body);
    }

    /// <summary>Returns one transfer, or 404.</summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType<TransferResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var transfer = await transfers.GetAsync(id, ct);
        return transfer is null
            ? TransferNotFound(id)
            : Ok(TransferResponse.From(transfer));
    }

    /// <summary>Cancels a PENDING transfer. 409 if it is in any other status.</summary>
    [HttpPatch("{id:long}/cancel")]
    [ProducesResponseType<TransferResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(long id, CancellationToken ct)
    {
        var result = await transfers.CancelAsync(id, ct);

        return result.Outcome switch
        {
            CancelOutcome.Cancelled => Ok(TransferResponse.From(result.Transfer!)),
            CancelOutcome.NotFound => TransferNotFound(id),
            _ => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Transfer cannot be cancelled",
                detail: $"Transfer {id} is {result.CurrentStatus}; only PENDING transfers can be cancelled."),
        };
    }

    private ObjectResult TransferNotFound(long id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Transfer not found", detail: $"Transfer {id} does not exist.");
}