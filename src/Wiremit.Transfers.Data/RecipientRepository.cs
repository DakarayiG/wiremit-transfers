using Dapper;
using Npgsql;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Data;

public sealed class RecipientRepository(NpgsqlDataSource dataSource) : IRecipientRepository
{
    public async Task<long?> GetOwnerIdAsync(long recipientId, CancellationToken ct)
    {
        const string sql = "SELECT customer_id FROM recipients WHERE id = @Id;";

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<long?>(
            new CommandDefinition(sql, new { Id = recipientId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<Recipient>> ListForCustomerAsync(long customerId, CancellationToken ct)
    {
        const string sql = """
            SELECT id AS Id, customer_id AS CustomerId, full_name AS FullName
            FROM recipients
            WHERE customer_id = @CustomerId
            ORDER BY full_name;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<Recipient>(
            new CommandDefinition(sql, new { CustomerId = customerId }, cancellationToken: ct));
        return rows.AsList();
    }
}