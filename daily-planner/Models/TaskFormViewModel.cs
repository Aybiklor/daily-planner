using System.ComponentModel.DataAnnotations;

namespace daily_planner.Models;

public sealed class TaskFormViewModel
{
    public int? Id { get; set; }
    public string? ReturnUrl { get; set; }

    [Required(ErrorMessage = "Введите название задачи.")]
    [StringLength(200, ErrorMessage = "Название не должно быть длиннее 200 символов.")]
    [Display(Name = "Название")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Описание не должно быть длиннее 2000 символов.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Срок")]
    public DateTime? DueAtLocal { get; set; }

    [Required]
    [RegularExpression("^(low|medium|high)$")]
    [Display(Name = "Приоритет")]
    public string Priority { get; set; } = "medium";

    [Required]
    [RegularExpression("^(open|done)$")]
    [Display(Name = "Статус")]
    public string Status { get; set; } = "open";

    [Display(Name = "Спринт")]
    public int? SprintId { get; set; }
}
