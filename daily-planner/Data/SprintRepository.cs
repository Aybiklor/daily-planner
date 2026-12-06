using daily_planner.Models;
using Npgsql;

namespace daily_planner.Data;

public sealed class SprintRepository(NpgsqlDataSource dataSource)
{
    public async Task<IReadOnlyList<Sprint>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name, description, start_date, end_date, status
            FROM sprints
            ORDER BY start_date DESC, id DESC;
            """;

        var sprints = new List<Sprint>();
        await using var command = dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            sprints.Add(ReadSprint(reader));
        }

        return sprints;
    }

    public async Task<Sprint?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name, description, start_date, end_date, status
            FROM sprints
            WHERE status = 'active'
            ORDER BY start_date DESC, id DESC
            LIMIT 1;
            """;

        await using var command = dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ReadSprint(reader);
    }

    private static Sprint ReadSprint(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Description = reader.IsDBNull(2) ? null : reader.GetString(2),
        StartDate = reader.GetFieldValue<DateOnly>(3),
        EndDate = reader.GetFieldValue<DateOnly>(4),
        Status = reader.GetString(5)
    };
}
