namespace Wiremit.Transfers.Core;

// Interfaces only: Core says WHAT it needs from storage; the Data project decides HOW (SQL).
// This keeps business rules free of database code and easy to unit test.

public interface ICustomerRepository
{
    Task<bool> ExistsAsync(long customerId, CancellationToken ct);

    Task<IReadOnlyList<Customer>> ListAsync(CancellationToken ct);
}

public interface IRecipientRepository
{
    /// <summary>Returns the id of the customer who owns the recipient, or null if the recipient doesn't exist.</summary>
    Task<long?> GetOwnerIdAsync(long recipientId, CancellationToken ct);

    Task<IReadOnlyList<Recipient>> ListForCustomerAsync(long customerId, CancellationToken ct);
}

public interface ITransferRepository
{
    Task<Transfer> CreatePendingAsync(long customerId, long recipientId, decimal amount, decimal fee, CancellationToken ct);

    Task<Transfer?> GetByIdAsync(long id, CancellationToken ct);

    /// <summary>Newest first. status = null means all statuses.</summary>
    Task<IReadOnlyList<Transfer>> ListForCustomerAsync(long customerId, string? status, CancellationToken ct);

    /// <summary>
    /// Sets status to CANCELLED only if it is currently PENDING, in one atomic UPDATE.
    /// Returns the updated transfer, or null if nothing was updated.
    /// </summary>
    Task<Transfer?> CancelIfPendingAsync(long id, CancellationToken ct);
}

public interface IDatabaseHealth
{
    Task<bool> CanConnectAsync(CancellationToken ct);
}