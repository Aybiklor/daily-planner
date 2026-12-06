namespace daily_planner.Models;

public sealed class TaskListViewModel
{
    public required IReadOnlyList<TaskItem> Tasks { get; init; }
    public required string? StatusFilter { get; init; }
    public required int TotalCount { get; init; }
}
