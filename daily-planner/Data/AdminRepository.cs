using daily_planner.Models;
using Npgsql;

namespace daily_planner.Data;

public sealed class AdminRepository(NpgsqlDataSource dataSource)
{
    private const int PageSize = 50;

    public Task<AdminPage<AdminUserRow>> GetUsersAsync(int page, CancellationToken cancellationToken) =>
        ReadPageAsync(
            """
            SELECT id, name, email, created_at, is_admin
            FROM users
            ORDER BY id
            LIMIT @limit OFFSET @offset
            """,
            reader => new AdminUserRow(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetFieldValue<DateTimeOffset>(3), reader.GetBoolean(4)),
            page, cancellationToken);

    public Task<AdminPage<AdminTaskRow>> GetTasksAsync(int page, CancellationToken cancellationToken) =>
        ReadPageAsync(
            """
            SELECT t.id, t.title, t.description, t.due_at, t.priority, t.status, t.created_at,
                   t.sprint_id, s.name, t.user_id, u.name
            FROM tasks t
            JOIN users u ON u.id = t.user_id
            LEFT JOIN sprints s ON s.id = t.sprint_id AND s.user_id = t.user_id
            ORDER BY t.id
            LIMIT @limit OFFSET @offset
            """,
            reader => new AdminTaskRow(TaskRepository.ReadTask(reader),
                new AdminOwner(reader.GetInt32(9), reader.GetString(10))),
            page, cancellationToken);

    public Task<AdminPage<AdminSprintRow>> GetSprintsAsync(int page, CancellationToken cancellationToken) =>
        ReadPageAsync(
            """
            SELECT s.id, s.name, s.description, s.start_date, s.end_date, s.status, s.user_id, u.name
            FROM sprints s
            JOIN users u ON u.id = s.user_id
            ORDER BY s.id
            LIMIT @limit OFFSET @offset
            """,
            reader => new AdminSprintRow(SprintRepository.ReadStoredSprint(reader),
                new AdminOwner(reader.GetInt32(6), reader.GetString(7))),
            page, cancellationToken);

    private async Task<AdminPage<T>> ReadPageAsync<T>(
        string sql, Func<NpgsqlDataReader, T> readRow, int page, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand(sql);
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
