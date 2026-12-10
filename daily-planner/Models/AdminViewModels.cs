using System.ComponentModel.DataAnnotations;

namespace daily_planner.Models;

public sealed record AdminUserRow(int Id, string Name, string Email, DateTimeOffset CreatedAt, bool IsAdmin);
public sealed record AdminOwner(int Id, string Name);
public sealed record AdminTaskRow(TaskItem Task, AdminOwner Owner);
public sealed record AdminSprintRow(Sprint Sprint, AdminOwner Owner);
public sealed record AdminSprintOption(int Id, string Name);

public sealed record AdminPagination(int Number, bool HasNext);
public sealed record AdminPage<T>(IReadOnlyList<T> Rows, AdminPagination Pagination);

public sealed class AdminSprintFormViewModel : SprintFormViewModel
{
    [Display(Name = "Статус в базе")]
    [Required]
    [RegularExpression("^(planned|active|completed)$", ErrorMessage = "Выберите статус спринта.")]
    public string Status { get; set; } = "planned";
}
