namespace Wiremit.Transfers.Core;

/// <summary>Outcome of creating a transfer: either the saved transfer, or which field was wrong and why.</summary>
public sealed record CreateTransferResult(Transfer? Transfer, string? ErrorField, string? ErrorMessage)
{
    public bool Succeeded => Transfer is not null;

    public static CreateTransferResult Success(Transfer transfer) => new(transfer, null, null);
    public static CreateTransferResult Invalid(string field, string message) => new(null, field, message);
}

public enum CancelOutcome { Cancelled, NotFound, NotPending }

/// <summary>Outcome of a cancel. CurrentStatus is set when the transfer exists but was not PENDING.</summary>
public sealed record CancelTransferResult(CancelOutcome Outcome, Transfer? Transfer = null, string? CurrentStatus = null);

/// <summary>
/// The business steps for transfers. Knows the rules, not the database:
/// storage is reached only through the repository interfaces.
/// </summary>
public sealed class TransferService(
    ICustomerRepository customers,
    IRecipientRepository recipients,
    ITransferRepository transfers)
{
    public async Task<CreateTransferResult> CreateAsync(long customerId, long recipientId, decimal amount, CancellationToken ct)
    {
        var amountError = TransferRules.ValidateAmount(amount);
        if (amountError is not null)
            return CreateTransferResult.Invalid("amount", amountError);

        if (!await customers.ExistsAsync(customerId, ct))
            return CreateTransferResult.Invalid("customerId", $"Customer {customerId} does not exist.");

        var ownerId = await recipients.GetOwnerIdAsync(recipientId, ct);
        if (ownerId is null)
            return CreateTransferResult.Invalid("recipientId", $"Recipient {recipientId} does not exist.");

        if (ownerId != customerId)
            return CreateTransferResult.Invalid("recipientId", $"Recipient {recipientId} does not belong to customer {customerId}.");

        var fee = FeeCalculator.CalculateFee(amount);
        var transfer = await transfers.CreatePendingAsync(customerId, recipientId, amount, fee, ct);
        return CreateTransferResult.Success(transfer);
    }

    public Task<Transfer?> GetAsync(long id, CancellationToken ct) => transfers.GetByIdAsync(id, ct);

    public async Task<CancelTransferResult> CancelAsync(long id, CancellationToken ct)
    {
        // Try the cancel first. Checking the status and then updating in two steps would let
        // two simultaneous requests both see PENDING; the single conditional UPDATE cannot.
        var cancelled = await transfers.CancelIfPendingAsync(id, ct);
        if (cancelled is not null)
            return new CancelTransferResult(CancelOutcome.Cancelled, cancelled);

        // Nothing was updated: find out whether the transfer is missing or just not PENDING.
        var existing = await transfers.GetByIdAsync(id, ct);
        return existing is null
            ? new CancelTransferResult(CancelOutcome.NotFound)
            : new CancelTransferResult(CancelOutcome.NotPending, existing, existing.Status);
    }

    /// <summary>Returns null when the customer doesn't exist. status must already be a valid TransferStatus or null.</summary>
    public async Task<IReadOnlyList<Transfer>?> ListForCustomerAsync(long customerId, string? status, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(customerId, ct))
            return null;

        return await transfers.ListForCustomerAsync(customerId, status, ct);
    }
}