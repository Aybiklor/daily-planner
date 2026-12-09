namespace daily_planner.Models;

public sealed class CalendarPageViewModel
{
    public required DateOnly Today { get; init; }
    public required string ZoneName { get; init; }
    public required DateOnly SelectedDate { get; init; }
    public required DateOnly MonthStart { get; init; }
    public required string MonthLabel { get; init; }
    public required IReadOnlyList<CalendarDayCellViewModel> Days { get; init; }
    public required IReadOnlyList<TaskItem> SelectedTasks { get; init; }
    public required IReadOnlyList<TaskItem> UpcomingTasks { get; init; }
    public required DateOnly PreviousMonth { get; init; }
    public required DateOnly NextMonth { get; init; }
}

public sealed record CalendarDayCellViewModel(DateOnly? Date, int TaskCount, bool IsToday, bool IsSelected, IReadOnlyList<string> SprintNames);
