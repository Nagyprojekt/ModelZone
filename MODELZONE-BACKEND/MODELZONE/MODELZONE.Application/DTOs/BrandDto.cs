using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs;

public class BrandDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "A márka neve kötelező!")]
    [StringLength(100, ErrorMessage = "A márka neve maximum 100 karakter lehet!")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "A leírás maximum 1000 karakter lehet!")]
    public string? Description { get; set; }
}
