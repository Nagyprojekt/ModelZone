using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs
{
    public class RegisterDto
    {
        // A vásárló teljes neve (megjelenítésre). A bejelentkezés e-mail-címmel történik.
        [Required(ErrorMessage = "A név megadása kötelező!")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "A név 2 és 100 karakter közötti legyen!")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Az e-mail-cím megadása kötelező!")]
        [EmailAddress(ErrorMessage = "Érvénytelen e-mail-cím!")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A jelszó megadása kötelező!")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "A jelszó 6 és 100 karakter közötti legyen!")]
        public string Password { get; set; } = string.Empty;
    }
}
