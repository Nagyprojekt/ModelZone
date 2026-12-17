using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs;

public class ShopSettingsDto
{
    [Required(ErrorMessage = "A webshop neve kötelező!")]
    [StringLength(100, ErrorMessage = "A webshop neve maximum 100 karakter lehet!")]
    public string ShopName { get; set; } = string.Empty;

    [Required(ErrorMessage = "A kapcsolati e-mail-cím kötelező!")]
    [EmailAddress(ErrorMessage = "Érvénytelen e-mail-cím!")]
    [StringLength(150, ErrorMessage = "Az e-mail-cím maximum 150 karakter lehet!")]
    public string ContactEmail { get; set; } = string.Empty;

    [Range(0, 100000000, ErrorMessage = "A szállítási díj nem lehet negatív!")]
    public decimal ShippingFee { get; set; }

    [Range(0, 100000000, ErrorMessage = "Az ingyenes szállítás határa nem lehet negatív!")]
    public decimal FreeShippingFrom { get; set; }
}
