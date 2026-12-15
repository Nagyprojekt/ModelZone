using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs;

public class ChangeEmailDto
{
    [Required(ErrorMessage = "Az új e-mail-cím megadása kötelező!")]
    [EmailAddress(ErrorMessage = "Érvénytelen e-mail-cím!")]
    public string NewEmail { get; set; } = string.Empty;

    // A módosítás megerősítéséhez a jelenlegi jelszó kell.
    [Required(ErrorMessage = "A jelenlegi jelszó megadása kötelező!")]
    public string CurrentPassword { get; set; } = string.Empty;
}
