using System.Globalization;

namespace daily_planner.Models;

public sealed class DashboardViewModel
{
    public required DateOnly Today { get; init; }
    public required string ZoneName { get; init; }
    public required string TodayLabel { get; init; }
    public required IReadOnlyList<TaskItem> TodayTasks { get; init; }
    public required IReadOnlyList<TaskItem> UpcomingTasks { get; init; }
    public required IReadOnlyList<CalendarDayViewModel> CalendarDays { get; init; }
    public required IReadOnlyList<Sprint> CalendarSprints { get; init; }
    public required int CalendarLeadingDays { get; init; }
    public required Sprint? ActiveSprint { get; init; }
    public required int CompletedTaskCount { get; init; }
    public required int DueTodayCount { get; init; }
    public required int OverdueTaskCount { get; init; }
    public required int SprintTaskCount { get; init; }
    public required int SprintCompletedTaskCount { get; init; }
    public required IReadOnlyList<int> WeekCompletedCounts { get; init; }
    public int WeekCompletedCount => WeekCompletedCounts.Sum();
    public int SprintProgressPercent => SprintTaskCount == 0
        ? 0
        : (int)Math.Round(SprintCompletedTaskCount * 100d / SprintTaskCount);
    public string MonthLabel => Today.ToDateTime(TimeOnly.MinValue)
        .ToString("MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
}

public sealed record CalendarDayViewModel(int Day, int TaskCount, bool IsToday, IReadOnlyList<string> SprintNames);
