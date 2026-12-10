using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Api.Contracts;

/// <summary>
/// Body of POST /transfers. Fields are nullable so a missing field can be reported
/// as "required" instead of silently becoming 0.
/// </summary>
public sealed record CreateTransferRequest(long? CustomerId, long? RecipientId, decimal? Amount);

/// <summary>What the API returns for a transfer. Kept separate from the database row on purpose.</summary>
public sealed record TransferResponse(
    long Id,
    long CustomerId,
    long RecipientId,
    decimal Amount,
    decimal Fee,
    decimal Total,
    string Currency,
    string Status,
    DateTime CreatedAt)
{
    public static TransferResponse From(Transfer t) =>
        new(t.Id, t.CustomerId, t.RecipientId, t.Amount, t.Fee, t.Total, "USD", t.Status, t.CreatedAt);
}

public sealed record CustomerResponse(long Id, string FullName, string Email);

public sealed record RecipientResponse(long Id, long CustomerId, string FullName);

public sealed record FeeQuoteResponse(decimal Amount, decimal Fee, decimal Total, string Currency);