namespace daily_planner.Models;

public sealed class TaskListViewModel
{
    public required IReadOnlyList<TaskItem> Tasks { get; init; }
    public required string? StatusFilter { get; init; }
    public required string? ScopeFilter { get; init; }
    public required string? SearchQuery { get; init; }
    public required int? SprintFilter { get; init; }
    public required IReadOnlyList<Sprint> Sprints { get; init; }
    public required DateOnly? DueFrom { get; init; }
    public required DateOnly? DueTo { get; init; }
    public required string DueMode { get; init; }
    public required string SortBy { get; init; }
    public required bool Descending { get; init; }
    public string? FilterError { get; init; }
    public required int TotalCount { get; init; }
    public required int MatchingCount { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required string ZoneName { get; init; }
}
