using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs;

public class CreateCouponDto
{
    [Required(ErrorMessage = "A kuponkód megadása kötelező!")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "A kuponkód 2 és 50 karakter közötti legyen!")]
    public string Code { get; set; } = string.Empty;

    // "percent" (százalékos) vagy "fixed" (fix összeg forintban)
    [Required(ErrorMessage = "A kupon típusa kötelező!")]
    public string Type { get; set; } = "percent";

    [Range(0.01, 100000000, ErrorMessage = "Az értéknek pozitívnak kell lennie!")]
    public decimal Value { get; set; }
}
