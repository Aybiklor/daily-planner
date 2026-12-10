using daily_planner.Models;
using Npgsql;
using NpgsqlTypes;
using System.Text;

namespace daily_planner.Data;

public sealed class TaskRepository(NpgsqlDataSource dataSource, CurrentUser currentUser)
{
    public async Task<TaskSearchResult> SearchAsync(TaskQuery query, CancellationToken cancellationToken = default)
    {
        var where = new StringBuilder("t.user_id = @user_id");
        if (query.Status is not null) where.Append(" AND t.status = @status");
        if (query.Scope == "completed") where.Append(" AND t.status = 'done'");
        if (query.Scope == "today") where.Append(" AND t.status <> 'done' AND t.due_at >= @today_start AND t.due_at >= @now AND t.due_at < @tomorrow_start");
        if (query.Scope == "overdue") where.Append(" AND t.status <> 'done' AND t.due_at < @now");
        if (query.SprintId.HasValue) where.Append(" AND t.sprint_id = @sprint_id");
        if (query.DueMode == "dated") where.Append(" AND t.due_at IS NOT NULL");
        if (query.DueMode == "undated") where.Append(" AND t.due_at IS NULL");
        if (query.FromUtc.HasValue) where.Append(" AND t.due_at >= @from_utc");
        if (query.ToExclusiveUtc.HasValue) where.Append(" AND t.due_at < @to_utc");
        if (query.Search is not null) where.Append(" AND (t.title ILIKE @search OR t.description ILIKE @search)");

        NpgsqlCommand Command(string sql)
        {
            var command = dataSource.CreateCommand(sql);
            command.Parameters.AddWithValue("user_id", currentUser.Id);
            if (query.Status is not null) command.Parameters.AddWithValue("status", query.Status);
            if (query.SprintId.HasValue) command.Parameters.AddWithValue("sprint_id", query.SprintId.Value);
            if (query.FromUtc.HasValue) command.Parameters.AddWithValue("from_utc", query.FromUtc.Value);
            if (query.ToExclusiveUtc.HasValue) command.Parameters.AddWithValue("to_utc", query.ToExclusiveUtc.Value);
            if (query.Search is not null) command.Parameters.AddWithValue("search", $"%{query.Search}%");
            if (query.Scope == "today")
            {
                command.Parameters.AddWithValue("today_start", query.TodayStartUtc);
                command.Parameters.AddWithValue("tomorrow_start", query.TomorrowStartUtc);
            }
            if (query.Scope is "today" or "overdue") command.Parameters.AddWithValue("now", query.NowUtc);
            return command;
        }

        await using var totalCommand = dataSource.CreateCommand("SELECT count(*) FROM tasks WHERE user_id = @user_id");
        totalCommand.Parameters.AddWithValue("user_id", currentUser.Id);
        var total = Convert.ToInt32(await totalCommand.ExecuteScalarAsync(cancellationToken));

        await using var countCommand = Command($"SELECT count(*) FROM tasks t WHERE {where}");
        var matching = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));
        var page = Math.Clamp(query.Page, 1, Math.Max(1, (matching + query.PageSize - 1) / query.PageSize));
        var sortColumn = query.SortBy switch
        {
            "title" => "t.title",
            "description" => "t.description",
            "priority" => "CASE t.priority WHEN 'low' THEN 0 WHEN 'medium' THEN 1 ELSE 2 END",
            "status" => "t.status",
            "sprint" => "s.name",
            "created" => "t.created_at",
            _ => "t.due_at"
        };
        var sortDirection = query.Descending ? "DESC" : "ASC";
        var sql = $"""
            SELECT t.id, t.title, t.description, t.due_at, t.priority, t.status,
                   t.created_at, t.sprint_id, s.name AS sprint_name
            FROM tasks t
            LEFT JOIN sprints s ON s.id = t.sprint_id AND s.user_id = t.user_id
            WHERE {where}
            ORDER BY {sortColumn} {sortDirection} NULLS LAST, t.id
            LIMIT @limit OFFSET @offset
            """;
        await using var listCommand = Command(sql);
        listCommand.Parameters.AddWithValue("limit", query.PageSize);
        listCommand.Parameters.AddWithValue("offset", (page - 1) * query.PageSize);
        var tasks = new List<TaskItem>();
        await using var reader = await listCommand.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) tasks.Add(ReadTask(reader));
        return new TaskSearchResult(tasks, matching, total, page);
    }

    public async Task<(int Total, int Done)> GetSprintStatsAsync(int sprintId, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT count(*), count(*) FILTER (WHERE status = 'done') FROM tasks WHERE user_id = @user_id AND sprint_id = @sprint_id");
        command.Parameters.AddWithValue("user_id", currentUser.Id);
        command.Parameters.AddWithValue("sprint_id", sprintId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return (checked((int)reader.GetInt64(0)), checked((int)reader.GetInt64(1)));
    }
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

    public Task<bool> UpdateAsync(TaskItem task, CancellationToken cancellationToken = default) =>
        UpdateOwnedTaskAsync(dataSource, currentUser.Id, task, cancellationToken);

    internal static async Task<bool> UpdateOwnedTaskAsync(
        NpgsqlDataSource dataSource, int userId, TaskItem task, CancellationToken cancellationToken)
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
        command.Parameters.AddWithValue("user_id", userId);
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

    internal static TaskItem ReadTask(NpgsqlDataReader reader) => new()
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
