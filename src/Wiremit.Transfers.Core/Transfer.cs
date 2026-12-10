namespace Wiremit.Transfers.Core;

/// <summary>One row of the transfers table.</summary>
public sealed class Transfer
{
    public long Id { get; init; }
    public long CustomerId { get; init; }
    public long RecipientId { get; init; }
    public decimal Amount { get; init; }
    public decimal Fee { get; init; }
    public decimal Total { get; init; }
    public string Status { get; init; } = TransferStatus.Pending;
    public DateTime CreatedAt { get; init; }
}