namespace MODELZONE.Application.DTOs.Order
{
    // A kosár árazása (részösszeg, kupon, szállítás, végösszeg) a pénztár oldalhoz.
    public class OrderQuoteDto
    {
        public decimal Subtotal { get; set; }

        public decimal Discount { get; set; }

        public decimal ShippingFee { get; set; }

        public decimal Total { get; set; }

        // Az érvényes kupon kódja (üres, ha nincs vagy érvénytelen)
        public string CouponCode { get; set; } = string.Empty;

        // Hibaüzenet, ha a megadott kuponkód nem használható
        public string? CouponMessage { get; set; }
    }
}
