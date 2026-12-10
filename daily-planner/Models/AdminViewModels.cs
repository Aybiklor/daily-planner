namespace daily_planner.Models;

public sealed record AdminUserRow(int Id, string Name, string Email, DateTimeOffset CreatedAt, bool IsAdmin);
public sealed record AdminOwner(int Id, string Name);
public sealed record AdminTaskRow(TaskItem Task, AdminOwner Owner);
public sealed record AdminSprintRow(Sprint Sprint, AdminOwner Owner);

public sealed record AdminPagination(int Number, bool HasNext);
public sealed record AdminPage<T>(IReadOnlyList<T> Rows, AdminPagination Pagination);
