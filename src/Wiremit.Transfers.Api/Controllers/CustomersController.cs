using Microsoft.AspNetCore.Mvc;
using Wiremit.Transfers.Api.Contracts;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Api.Controllers;

[ApiController]
[Route("customers")]
[Produces("application/json")]
public sealed class CustomersController(
    TransferService transfers,
    ICustomerRepository customers,
    IRecipientRepository recipients) : ControllerBase
{
    /// <summary>All customers (used by the web page's customer picker).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CustomerResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var list = await customers.ListAsync(ct);
        return Ok(list.Select(c => new CustomerResponse(c.Id, c.FullName, c.Email)));
    }

    /// <summary>A customer's saved recipients.</summary>
    [HttpGet("{id:long}/recipients")]
    [ProducesResponseType<IReadOnlyList<RecipientResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListRecipients(long id, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(id, ct))
            return CustomerNotFound(id);

        var list = await recipients.ListForCustomerAsync(id, ct);
        return Ok(list.Select(r => new RecipientResponse(r.Id, r.CustomerId, r.FullName)));
    }

    /// <summary>Lists a customer's transfers, newest first. Optional ?status= filter (case-insensitive).</summary>
    [HttpGet("{id:long}/transfers")]
    [ProducesResponseType<IReadOnlyList<TransferResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListTransfers(long id, [FromQuery] string? status, CancellationToken ct)
    {
        string? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!TransferStatus.TryParse(status, out var parsed))
            {
                ModelState.AddModelError("status", $"status must be one of: {string.Join(", ", TransferStatus.All)}.");
                return ValidationProblem(ModelState);
            }
            statusFilter = parsed;
        }

        var list = await transfers.ListForCustomerAsync(id, statusFilter, ct);
        if (list is null)
            return CustomerNotFound(id);

        return Ok(list.Select(TransferResponse.From));
    }

    private ObjectResult CustomerNotFound(long id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Customer not found", detail: $"Customer {id} does not exist.");
}