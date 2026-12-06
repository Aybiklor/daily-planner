namespace daily_planner.Models;

public sealed class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public string Priority { get; set; } = "medium";
    public string Status { get; set; } = "open";
    public DateTimeOffset CreatedAt { get; set; }
    public int? SprintId { get; set; }
    public string? SprintName { get; set; }
}
