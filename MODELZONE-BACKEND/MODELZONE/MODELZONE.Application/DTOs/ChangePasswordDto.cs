using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs;

public class ChangePasswordDto
{
    [Required(ErrorMessage = "A jelenlegi jelszó megadása kötelező!")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Az új jelszó megadása kötelező!")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Az új jelszó 6 és 100 karakter közötti legyen!")]
    public string NewPassword { get; set; } = string.Empty;
}
