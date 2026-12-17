using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs;

public class ProductDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "A termék neve kötelező!")]
    [StringLength(150, ErrorMessage = "A termék neve maximum 150 karakter lehet!")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "A leírás maximum 2000 karakter lehet!")]
    public string? Description { get; set; }

    [Range(0.01, 100000000, ErrorMessage = "Az árnak pozitívnak kell lennie!")]
    public decimal Price { get; set; }

    [Range(0.01, 100000000, ErrorMessage = "A korábbi árnak pozitívnak kell lennie!")]
    public decimal? OldPrice { get; set; }

    [Range(0, 1000000, ErrorMessage = "A készlet nem lehet negatív!")]
    public int Stock { get; set; }

    [StringLength(500, ErrorMessage = "A kép elérési útja maximum 500 karakter lehet!")]
    public string? ImageUrl { get; set; }

    [StringLength(50, ErrorMessage = "A jelölés maximum 50 karakter lehet!")]
    public string? Badge { get; set; }

    [StringLength(50, ErrorMessage = "A darabszám / méretarány maximum 50 karakter lehet!")]
    public string? Pieces { get; set; }

    [StringLength(20, ErrorMessage = "A korosztály maximum 20 karakter lehet!")]
    public string? Age { get; set; }

    // Az admin ezzel kapcsolja ki/be a terméket a webshopban.
    public bool IsAvailable { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Érvényes kategóriát kell választani!")]
    public int CategoryId { get; set; }

    public string? CategoryName { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Érvényes márkát kell választani!")]
    public int BrandId { get; set; }

    public string? BrandName { get; set; }
}
