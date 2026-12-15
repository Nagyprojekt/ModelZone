using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Az e-mail-cím megadása kötelező!")]
        [EmailAddress(ErrorMessage = "Érvénytelen e-mail-cím!")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A jelszó megadása kötelező!")]
        public string Password { get; set; } = string.Empty;
    }
}
