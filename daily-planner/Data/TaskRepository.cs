using daily_planner.Models;
using Npgsql;
using NpgsqlTypes;

namespace daily_planner.Data;

public sealed class TaskRepository(NpgsqlDataSource dataSource, CurrentUser currentUser)
{
    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT t.id, t.title, t.description, t.due_at, t.priority, t.status,
                   t.created_at, t.sprint_id, s.name AS sprint_name
            FROM tasks AS t
            LEFT JOIN sprints AS s ON s.id = t.sprint_id AND s.user_id = t.user_id
            WHERE t.user_id = @user_id
            ORDER BY t.due_at NULLS LAST, t.id;
            """;

        var tasks = new List<TaskItem>();
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            tasks.Add(ReadTask(reader));
        }

        return tasks;
    }

    public async Task<TaskItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT t.id, t.title, t.description, t.due_at, t.priority, t.status,
                   t.created_at, t.sprint_id, s.name AS sprint_name
            FROM tasks AS t
            LEFT JOIN sprints AS s ON s.id = t.sprint_id AND s.user_id = t.user_id
            WHERE t.id = @id AND t.user_id = @user_id;
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadTask(reader) : null;
    }

    public async Task<int> CreateAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO tasks (user_id, title, description, due_at, priority, status, sprint_id)
            VALUES (@user_id, @title, @description, @due_at, @priority, @status, @sprint_id)
            RETURNING id;
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        AddTaskParameters(command, task);
        var id = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(id);
    }

    public async Task<bool> UpdateAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE tasks
            SET title = @title, description = @description, due_at = @due_at,
                priority = @priority, status = @status, sprint_id = @sprint_id
            WHERE id = @id AND user_id = @user_id;
            """;

        await using var command = dataSource.CreateCommand(sql);
        AddTaskParameters(command, task);
        command.Parameters.AddWithValue("id", task.Id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> SetStatusAsync(int id, string status, string expectedStatus, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE tasks SET status = @status WHERE id = @id AND user_id = @user_id AND status = @expected_status;";
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("status", status);
        command.Parameters.AddWithValue("expected_status", expectedStatus);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM tasks WHERE id = @id AND user_id = @user_id;";
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static void AddTaskParameters(NpgsqlCommand command, TaskItem task)
    {
        command.Parameters.AddWithValue("title", task.Title);
        command.Parameters.Add("description", NpgsqlDbType.Text).Value = (object?)task.Description ?? DBNull.Value;
        command.Parameters.Add("due_at", NpgsqlDbType.TimestampTz).Value = (object?)task.DueAt ?? DBNull.Value;
        command.Parameters.AddWithValue("priority", task.Priority);
        command.Parameters.AddWithValue("status", task.Status);
        command.Parameters.Add("sprint_id", NpgsqlDbType.Integer).Value = (object?)task.SprintId ?? DBNull.Value;
    }

    private static TaskItem ReadTask(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        Title = reader.GetString(1),
        Description = reader.IsDBNull(2) ? null : reader.GetString(2),
        DueAt = reader.IsDBNull(3) ? null : reader.GetFieldValue<DateTimeOffset>(3),
        Priority = reader.GetString(4),
        Status = reader.GetString(5),
        CreatedAt = reader.GetFieldValue<DateTimeOffset>(6),
        SprintId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
        SprintName = reader.IsDBNull(8) ? null : reader.GetString(8)
    };
}
