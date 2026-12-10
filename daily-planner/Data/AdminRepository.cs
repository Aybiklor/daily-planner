using daily_planner.Models;
using Npgsql;

namespace daily_planner.Data;

public sealed class AdminRepository(NpgsqlDataSource dataSource)
{
    private const int PageSize = 50;

    private const string UsersSelect = "SELECT id, name, email, created_at, is_admin FROM users";
    private const string TasksSelect = """
        SELECT t.id, t.title, t.description, t.due_at, t.priority, t.status, t.created_at,
               t.sprint_id, s.name, t.user_id, u.name
        FROM tasks t
        JOIN users u ON u.id = t.user_id
        LEFT JOIN sprints s ON s.id = t.sprint_id AND s.user_id = t.user_id
        """;
    private const string SprintsSelect = """
        SELECT s.id, s.name, s.description, s.start_date, s.end_date, s.status, s.user_id, u.name
        FROM sprints s
        JOIN users u ON u.id = s.user_id
        """;

    public Task<AdminPage<AdminUserRow>> GetUsersAsync(int page, CancellationToken cancellationToken) =>
        ReadPageAsync(UsersSelect + " ORDER BY id", ReadUser, page, cancellationToken);

    public Task<AdminPage<AdminTaskRow>> GetTasksAsync(int page, CancellationToken cancellationToken) =>
        ReadPageAsync(TasksSelect + " ORDER BY t.id", ReadTask, page, cancellationToken);

    public Task<AdminPage<AdminSprintRow>> GetSprintsAsync(int page, CancellationToken cancellationToken) =>
        ReadPageAsync(SprintsSelect + " ORDER BY s.id", ReadSprint, page, cancellationToken);

    public Task<AdminUserRow?> GetUserAsync(int id, CancellationToken cancellationToken) =>
        ReadByIdAsync(UsersSelect + " WHERE id = @id", ReadUser, id, cancellationToken);

    public Task<AdminTaskRow?> GetTaskAsync(int id, CancellationToken cancellationToken) =>
        ReadByIdAsync(TasksSelect + " WHERE t.id = @id", ReadTask, id, cancellationToken);

    public Task<AdminSprintRow?> GetSprintAsync(int id, CancellationToken cancellationToken) =>
        ReadByIdAsync(SprintsSelect + " WHERE s.id = @id", ReadSprint, id, cancellationToken);

    public async Task<IReadOnlyList<AdminSprintOption>> GetSprintOptionsAsync(int ownerId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT id, name FROM sprints WHERE user_id = @user_id ORDER BY start_date DESC, id DESC");
        command.Parameters.AddWithValue("user_id", ownerId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var sprints = new List<AdminSprintOption>();
        while (await reader.ReadAsync(cancellationToken))
        {
            sprints.Add(new AdminSprintOption(reader.GetInt32(0), reader.GetString(1)));
        }

        return sprints;
    }

    public Task<bool> UpdateTaskAsync(int ownerId, TaskItem task, CancellationToken cancellationToken) =>
        TaskRepository.UpdateOwnedTaskAsync(dataSource, ownerId, task, cancellationToken);

    public async Task<bool> UpdateSprintAsync(Sprint sprint, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE sprints
            SET name = @name, description = @description, start_date = @start_date, end_date = @end_date, status = @status
            WHERE id = @id
            """;
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", sprint.Id);
        command.Parameters.AddWithValue("name", sprint.Name);
        command.Parameters.AddWithValue("description", (object?)sprint.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("start_date", sprint.StartDate);
        command.Parameters.AddWithValue("end_date", sprint.EndDate);
        command.Parameters.AddWithValue("status", sprint.Status);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static AdminUserRow ReadUser(NpgsqlDataReader reader) =>
        new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.GetFieldValue<DateTimeOffset>(3), reader.GetBoolean(4));

    private static AdminTaskRow ReadTask(NpgsqlDataReader reader) =>
        new(TaskRepository.ReadTask(reader), new AdminOwner(reader.GetInt32(9), reader.GetString(10)));

    private static AdminSprintRow ReadSprint(NpgsqlDataReader reader) =>
        new(SprintRepository.ReadStoredSprint(reader), new AdminOwner(reader.GetInt32(6), reader.GetString(7)));

    private async Task<T?> ReadByIdAsync<T>(
        string sql, Func<NpgsqlDataReader, T> readRow, int id, CancellationToken cancellationToken) where T : class
    {
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? readRow(reader) : null;
    }

    private async Task<AdminPage<T>> ReadPageAsync<T>(
        string sql, Func<NpgsqlDataReader, T> readRow, int page, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(sql + " LIMIT @limit OFFSET @offset");
        command.Parameters.AddWithValue("limit", PageSize + 1);
        command.Parameters.AddWithValue("offset", (page - 1L) * PageSize);

        var rows = new List<T>(PageSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (rows.Count < PageSize && await reader.ReadAsync(cancellationToken))
        {
            rows.Add(readRow(reader));
        }

        var hasNext = rows.Count == PageSize && await reader.ReadAsync(cancellationToken);
        return new AdminPage<T>(rows, new AdminPagination(page, hasNext));
    }
}
