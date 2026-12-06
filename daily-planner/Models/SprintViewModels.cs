namespace daily_planner.Models;

public sealed class SprintIndexViewModel
{
    public required IReadOnlyList<SprintCardViewModel> Sprints { get; init; }
}

public sealed class SprintDetailsViewModel
{
    public required Sprint Sprint { get; init; }
    public required IReadOnlyList<TaskItem> Tasks { get; init; }
    public required int CompletedTaskCount { get; init; }
    public int ProgressPercent => Tasks.Count == 0
        ? 0
        : (int)Math.Round(CompletedTaskCount * 100d / Tasks.Count);
}

public sealed record SprintCardViewModel(Sprint Sprint, int TaskCount, int CompletedTaskCount)
{
    public int ProgressPercent => TaskCount == 0
        ? 0
        : (int)Math.Round(CompletedTaskCount * 100d / TaskCount);
}
