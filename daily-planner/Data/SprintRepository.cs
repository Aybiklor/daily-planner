using daily_planner.Models;
using Npgsql;

namespace daily_planner.Data;

public sealed class SprintRepository(NpgsqlDataSource dataSource, CurrentUser currentUser, UserClock clock)
{
    public async Task<int> CreateAsync(Sprint sprint, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO sprints (user_id, name, description, start_date, end_date, status)
            VALUES (@user_id, @name, @description, @start_date, @end_date, 'planned')
            RETURNING id;
            """;
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        command.Parameters.AddWithValue("name", sprint.Name);
        command.Parameters.AddWithValue("description", (object?)sprint.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("start_date", sprint.StartDate);
        command.Parameters.AddWithValue("end_date", sprint.EndDate);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<IReadOnlyList<Sprint>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name, description, start_date, end_date, status
            FROM sprints
            WHERE user_id = @user_id
            ORDER BY start_date DESC, id DESC;
            """;

        var sprints = new List<Sprint>();
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            sprints.Add(ReadSprint(reader));
        }

        // The list is ordered newest first; only the first current interval is selected.
        var activeSeen = false;
        foreach (var sprint in sprints.Where(item => item.Status == "active"))
        {
            if (activeSeen) sprint.Status = "overlap";
            activeSeen = true;
        }

        return sprints;
    }

    public async Task<Sprint?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, name, description, start_date, end_date, status
            FROM sprints
            WHERE status <> 'completed' AND user_id = @user_id
              AND start_date <= @today AND end_date >= @today
            -- When intervals overlap, the most recently started sprint wins.
            ORDER BY start_date DESC, id DESC
            LIMIT 1;
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        command.Parameters.AddWithValue("today", clock.Today);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ReadSprint(reader);
    }

    public async Task<Sprint?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT id, name, description, start_date, end_date, status FROM sprints WHERE id = @id AND user_id = @user_id");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        Sprint sprint;
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            if (!await reader.ReadAsync(cancellationToken)) return null;
            sprint = ReadSprint(reader);
        }
        if (sprint.Status == "active")
        {
            var selected = await GetActiveAsync(cancellationToken);
            if (selected?.Id != id) sprint.Status = "overlap";
        }
        return sprint;
    }

    public async Task<bool> UpdateAsync(Sprint sprint, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "UPDATE sprints SET name = @name, description = @description, start_date = @start, end_date = @end WHERE id = @id AND user_id = @user_id");
        command.Parameters.AddWithValue("id", sprint.Id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        command.Parameters.AddWithValue("name", sprint.Name);
        command.Parameters.AddWithValue("description", (object?)sprint.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("start", sprint.StartDate);
        command.Parameters.AddWithValue("end", sprint.EndDate);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> SetCompletedAsync(int id, bool completed, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "UPDATE sprints SET status = @status WHERE id = @id AND user_id = @user_id");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        command.Parameters.AddWithValue("status", completed ? "completed" : "planned");
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand("DELETE FROM sprints WHERE id = @id AND user_id = @user_id");
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private Sprint ReadSprint(NpgsqlDataReader reader)
    {
        var sprint = ReadStoredSprint(reader);
        if (sprint.Status != "completed")
        {
            sprint.Status = sprint.StartDate > clock.Today ? "planned"
                : sprint.EndDate < clock.Today ? "expired"
                : "active";
        }

        return sprint;
    }

    internal static Sprint ReadStoredSprint(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Description = reader.IsDBNull(2) ? null : reader.GetString(2),
        StartDate = reader.GetFieldValue<DateOnly>(3),
        EndDate = reader.GetFieldValue<DateOnly>(4),
        Status = reader.GetString(5)
    };
}
