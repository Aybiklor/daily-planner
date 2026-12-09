namespace daily_planner.Models;

public sealed class TaskQuery
{
    public string? Status { get; init; }
    public string? Scope { get; init; }
    public string? Search { get; init; }
    public int? SprintId { get; init; }
    public string DueMode { get; init; } = "any";
    public DateTimeOffset? FromUtc { get; init; }
    public DateTimeOffset? ToExclusiveUtc { get; init; }
    public DateTimeOffset TodayStartUtc { get; init; }
    public DateTimeOffset TomorrowStartUtc { get; init; }
    public DateTimeOffset NowUtc { get; init; }
    public string SortBy { get; init; } = "due";
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
}

public sealed record TaskSearchResult(IReadOnlyList<TaskItem> Tasks, int MatchingCount, int TotalCount, int Page);
