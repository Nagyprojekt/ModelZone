using System.ComponentModel.DataAnnotations;

namespace MODELZONE.Application.DTOs.Order
{
    public class CreateOrderDto
    {
        [Required]
        public bool ConfirmOrder { get; set; } = true;

        [Required(ErrorMessage = "A név megadása kötelező!")]
        [StringLength(100, ErrorMessage = "A név maximum 100 karakter lehet!")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "A telefonszám megadása kötelező!")]
        [StringLength(30, ErrorMessage = "A telefonszám maximum 30 karakter lehet!")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "A szállítási cím megadása kötelező!")]
        [StringLength(250, ErrorMessage = "A szállítási cím maximum 250 karakter lehet!")]
        public string ShippingAddress { get; set; } = string.Empty;

        // Pl. "Házhozszállítás" vagy "Csomagpont"
        [Required(ErrorMessage = "A szállítási mód megadása kötelező!")]
        public string ShippingMethod { get; set; } = string.Empty;

        // Pl. "Bankkártya", "Utánvét" vagy "Átutalás"
        [Required(ErrorMessage = "A fizetési mód megadása kötelező!")]
        public string PaymentMethod { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "A kuponkód maximum 50 karakter lehet!")]
        public string? CouponCode { get; set; }

        [StringLength(500, ErrorMessage = "A megjegyzés maximum 500 karakter lehet!")]
        public string? Note { get; set; }
    }
}
