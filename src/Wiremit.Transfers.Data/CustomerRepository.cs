using Dapper;
using Npgsql;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Data;

public sealed class CustomerRepository(NpgsqlDataSource dataSource) : ICustomerRepository
{
    public async Task<bool> ExistsAsync(long customerId, CancellationToken ct)
    {
        const string sql = "SELECT EXISTS (SELECT 1 FROM customers WHERE id = @Id);";

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(sql, new { Id = customerId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<Customer>> ListAsync(CancellationToken ct)
    {
        const string sql = "SELECT id AS Id, full_name AS FullName, email AS Email FROM customers ORDER BY id;";

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<Customer>(new CommandDefinition(sql, cancellationToken: ct));
        return rows.AsList();
    }
}