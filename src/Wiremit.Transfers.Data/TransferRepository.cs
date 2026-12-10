using Dapper;
using Npgsql;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Data;

public sealed class TransferRepository(NpgsqlDataSource dataSource) : ITransferRepository
{
    // Column aliases map snake_case columns onto the C# property names Dapper fills in.
    private const string Columns = """
        id           AS Id,
        customer_id  AS CustomerId,
        recipient_id AS RecipientId,
        amount       AS Amount,
        fee          AS Fee,
        total        AS Total,
        status       AS Status,
        created_at   AS CreatedAt
        """;

    public async Task<Transfer> CreatePendingAsync(long customerId, long recipientId, decimal amount, decimal fee, CancellationToken ct)
    {
        const string sql = $"""
            INSERT INTO transfers (customer_id, recipient_id, amount, fee, total, status)
            VALUES (@CustomerId, @RecipientId, @Amount, @Fee, @Total, 'PENDING')
            RETURNING {Columns};
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleAsync<Transfer>(new CommandDefinition(sql, new
        {
            CustomerId = customerId,
            RecipientId = recipientId,
            Amount = amount,
            Fee = fee,
            Total = amount + fee,
        }, cancellationToken: ct));
    }

    public async Task<Transfer?> GetByIdAsync(long id, CancellationToken ct)
    {
        const string sql = $"SELECT {Columns} FROM transfers WHERE id = @Id;";

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<Transfer>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<Transfer>> ListForCustomerAsync(long customerId, string? status, CancellationToken ct)
    {
        // CAST tells PostgreSQL the parameter is text even when it is null (no filter).
        // id DESC breaks ties so the order is stable when two transfers share a timestamp.
        const string sql = $"""
            SELECT {Columns}
            FROM transfers
            WHERE customer_id = @CustomerId
              AND (CAST(@Status AS text) IS NULL OR status = @Status)
            ORDER BY created_at DESC, id DESC;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<Transfer>(
            new CommandDefinition(sql, new { CustomerId = customerId, Status = status }, cancellationToken: ct));
        return rows.AsList();
    }

    public async Task<Transfer?> CancelIfPendingAsync(long id, CancellationToken ct)
    {
        // The status check and the change happen in ONE statement. PostgreSQL locks the row while
        // updating it, so if two cancels race, the second re-checks the WHERE clause after the first
        // commits, finds the status is no longer PENDING, and updates nothing.
        const string sql = $"""
            UPDATE transfers
            SET status = 'CANCELLED'
            WHERE id = @Id AND status = 'PENDING'
            RETURNING {Columns};
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<Transfer>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: ct));
    }
}