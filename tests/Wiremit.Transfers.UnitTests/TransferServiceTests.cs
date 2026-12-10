using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.UnitTests;

/// <summary>
/// Tests the business steps with an in-memory fake instead of a database,
/// so they run in milliseconds and test only the rules.
/// </summary>
public class TransferServiceTests
{
    private readonly FakeStore _store = new();
    private readonly TransferService _service;

    public TransferServiceTests()
    {
        _store.Customers.UnionWith([1, 2]);
        _store.RecipientOwners[10] = 1;   // recipient 10 belongs to customer 1
        _store.RecipientOwners[20] = 2;   // recipient 20 belongs to customer 2
        _service = new TransferService(_store, _store, _store);
    }

    [Fact]
    public async Task Valid_request_saves_a_pending_transfer_with_fee_and_total()
    {
        var result = await _service.CreateAsync(1, 10, 100.00m, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(3.00m, result.Transfer!.Fee);
        Assert.Equal(103.00m, result.Transfer.Total);
        Assert.Equal(TransferStatus.Pending, result.Transfer.Status);
    }

    [Fact]
    public async Task Unknown_customer_is_rejected()
    {
        var result = await _service.CreateAsync(99, 10, 100m, CancellationToken.None);

        Assert.Equal("customerId", result.ErrorField);
        Assert.Empty(_store.Transfers);
    }

    [Fact]
    public async Task Unknown_recipient_is_rejected()
    {
        var result = await _service.CreateAsync(1, 99, 100m, CancellationToken.None);

        Assert.Equal("recipientId", result.ErrorField);
        Assert.Contains("does not exist", result.ErrorMessage);
    }

    [Fact]
    public async Task Recipient_of_another_customer_is_rejected()
    {
        var result = await _service.CreateAsync(1, 20, 100m, CancellationToken.None);

        Assert.Equal("recipientId", result.ErrorField);
        Assert.Contains("does not belong to customer 1", result.ErrorMessage);
        Assert.Empty(_store.Transfers);
    }

    [Fact]
    public async Task Invalid_amount_is_rejected_before_anything_is_saved()
    {
        var result = await _service.CreateAsync(1, 10, 5m, CancellationToken.None);

        Assert.Equal("amount", result.ErrorField);
        Assert.Empty(_store.Transfers);
    }

    [Fact]
    public async Task Pending_transfer_can_be_cancelled()
    {
        var created = (await _service.CreateAsync(1, 10, 50m, CancellationToken.None)).Transfer!;

        var result = await _service.CancelAsync(created.Id, CancellationToken.None);

        Assert.Equal(CancelOutcome.Cancelled, result.Outcome);
        Assert.Equal(TransferStatus.Cancelled, result.Transfer!.Status);
    }

    [Fact]
    public async Task Cancelling_twice_reports_not_pending_with_the_current_status()
    {
        var created = (await _service.CreateAsync(1, 10, 50m, CancellationToken.None)).Transfer!;
        await _service.CancelAsync(created.Id, CancellationToken.None);

        var second = await _service.CancelAsync(created.Id, CancellationToken.None);

        Assert.Equal(CancelOutcome.NotPending, second.Outcome);
        Assert.Equal(TransferStatus.Cancelled, second.CurrentStatus);
    }

    [Fact]
    public async Task Cancelling_an_unknown_transfer_reports_not_found()
    {
        var result = await _service.CancelAsync(12345, CancellationToken.None);

        Assert.Equal(CancelOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task Listing_for_an_unknown_customer_returns_null()
    {
        Assert.Null(await _service.ListForCustomerAsync(99, null, CancellationToken.None));
    }

    /// <summary>Plays the part of all three repositories, keeping data in memory.</summary>
    private sealed class FakeStore : ICustomerRepository, IRecipientRepository, ITransferRepository
    {
        public HashSet<long> Customers { get; } = [];
        public Dictionary<long, long> RecipientOwners { get; } = [];
        public List<Transfer> Transfers { get; } = [];

        public Task<bool> ExistsAsync(long customerId, CancellationToken ct) =>
            Task.FromResult(Customers.Contains(customerId));

        public Task<long?> GetOwnerIdAsync(long recipientId, CancellationToken ct) =>
            Task.FromResult(RecipientOwners.TryGetValue(recipientId, out var owner) ? owner : (long?)null);

        // Not used by TransferService; present only to satisfy the interfaces.
        public Task<IReadOnlyList<Customer>> ListAsync(CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Recipient>> ListForCustomerAsync(long customerId, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<Transfer> CreatePendingAsync(long customerId, long recipientId, decimal amount, decimal fee, CancellationToken ct)
        {
            var transfer = new Transfer
            {
                Id = Transfers.Count + 1, CustomerId = customerId, RecipientId = recipientId,
                Amount = amount, Fee = fee, Total = amount + fee,
                Status = TransferStatus.Pending, CreatedAt = DateTime.UtcNow,
            };
            Transfers.Add(transfer);
            return Task.FromResult(transfer);
        }

        public Task<Transfer?> GetByIdAsync(long id, CancellationToken ct) =>
            Task.FromResult(Transfers.SingleOrDefault(t => t.Id == id));

        public Task<IReadOnlyList<Transfer>> ListForCustomerAsync(long customerId, string? status, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Transfer>>(Transfers
                .Where(t => t.CustomerId == customerId && (status is null || t.Status == status))
                .OrderByDescending(t => t.CreatedAt).ToList());

        public Task<Transfer?> CancelIfPendingAsync(long id, CancellationToken ct)
        {
            var index = Transfers.FindIndex(t => t.Id == id && t.Status == TransferStatus.Pending);
            if (index < 0) return Task.FromResult<Transfer?>(null);

            var cancelled = new Transfer
            {
                Id = Transfers[index].Id, CustomerId = Transfers[index].CustomerId, RecipientId = Transfers[index].RecipientId,
                Amount = Transfers[index].Amount, Fee = Transfers[index].Fee, Total = Transfers[index].Total,
                Status = TransferStatus.Cancelled, CreatedAt = Transfers[index].CreatedAt,
            };
            Transfers[index] = cancelled;
            return Task.FromResult<Transfer?>(cancelled);
        }
    }
}