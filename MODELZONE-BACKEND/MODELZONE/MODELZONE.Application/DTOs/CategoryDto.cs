using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs;

public class CategoryDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "A kategória neve kötelező!")]
    [StringLength(100, ErrorMessage = "A kategória neve maximum 100 karakter lehet!")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "A leírás maximum 1000 karakter lehet!")]
    public string? Description { get; set; }

    // Főoldalon kiemelt kategória (legfeljebb 2 lehet).
    public bool IsFeatured { get; set; }
}
