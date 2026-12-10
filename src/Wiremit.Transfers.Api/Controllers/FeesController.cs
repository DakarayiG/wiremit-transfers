using Microsoft.AspNetCore.Mvc;
using Wiremit.Transfers.Api.Contracts;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Api.Controllers;

[ApiController]
[Route("fees")]
[Produces("application/json")]
public sealed class FeesController : ControllerBase
{
    /// <summary>
    /// Previews the fee and total for an amount, using the same FeeCalculator as POST /transfers,
    /// so the web page never has its own copy of the fee rule.
    /// </summary>
    [HttpGet("quote")]
    [ProducesResponseType<FeeQuoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public IActionResult Quote([FromQuery] decimal? amount)
    {
        var error = amount is null ? "amount is required." : TransferRules.ValidateAmount(amount.Value);
        if (error is not null)
        {
            ModelState.AddModelError("amount", error);
            return ValidationProblem(ModelState);
        }

        var fee = FeeCalculator.CalculateFee(amount!.Value);
        return Ok(new FeeQuoteResponse(amount.Value, fee, amount.Value + fee, "USD"));
    }
}