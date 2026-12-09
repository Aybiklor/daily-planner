using System.ComponentModel.DataAnnotations;

namespace daily_planner.Models;

public sealed class SprintFormViewModel : IValidatableObject
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Введите название спринта.")]
    [StringLength(120, ErrorMessage = "Название не должно быть длиннее 120 символов.")]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required(ErrorMessage = "Укажите начало спринта.")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = "Укажите окончание спринта.")]
    public DateOnly? EndDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && EndDate.HasValue && EndDate < StartDate)
            yield return new ValidationResult("Окончание не может быть раньше начала.", [nameof(EndDate)]);
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Введите название спринта.", [nameof(Name)]);
    }
}
