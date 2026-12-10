using System.ComponentModel.DataAnnotations;

namespace daily_planner.Models;

public class AccountProfileViewModel
{
    [Required(ErrorMessage = "Введите имя.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Имя должно содержать от 2 до 80 символов.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите электронную почту.")]
    [EmailAddress(ErrorMessage = "Введите корректный адрес почты.")]
    [StringLength(160)]
    public string Email { get; set; } = string.Empty;
}

public sealed class RegisterViewModel : AccountProfileViewModel
{
    [Required(ErrorMessage = "Введите пароль.")]
    [StringLength(128, MinimumLength = 10, ErrorMessage = "Пароль должен содержать от 10 до 128 символов.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Повторите пароль.")]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Введите электронную почту.")]
    [EmailAddress(ErrorMessage = "Введите корректный адрес почты.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Введите текущий пароль.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите новый пароль.")]
    [StringLength(128, MinimumLength = 10, ErrorMessage = "Пароль должен содержать от 10 до 128 символов.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Повторите новый пароль.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Пароли не совпадают.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}
