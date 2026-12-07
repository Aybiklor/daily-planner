using Npgsql;

namespace daily_planner.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(NpgsqlDataSource dataSource)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var lockCommand = new NpgsqlCommand("SELECT pg_advisory_xact_lock(26030701)", connection, transaction))
        {
            await lockCommand.ExecuteNonQueryAsync();
        }

        foreach (var fileName in new[] { "migration-auth.sql", "migration-status.sql", "schema.sql" })
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Database", fileName);
            var sql = await File.ReadAllTextAsync(path);
            await using var command = new NpgsqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }
}
