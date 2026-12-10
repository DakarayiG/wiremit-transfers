using Dapper;
using Npgsql;
using Wiremit.Transfers.Core;

namespace Wiremit.Transfers.Data;

public sealed class DatabaseHealth(NpgsqlDataSource dataSource) : IDatabaseHealth
{
    public async Task<bool> CanConnectAsync(CancellationToken ct)
    {
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(ct);
            await connection.ExecuteScalarAsync<int>(new CommandDefinition("SELECT 1;", cancellationToken: ct));
            return true;
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or OperationCanceledException)
        {
            // Any failure to reach or query the database means "not healthy".
            return false;
        }
    }
}