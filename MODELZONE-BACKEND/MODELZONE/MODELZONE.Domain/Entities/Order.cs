
namespace MODELZONE.Domain.Entities
{
    public class Order
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        // A rendelés leadásakor érvényes e-mail-cím (az admin listához).
        public string UserEmail { get; set; } = string.Empty;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        // A fizetendő végösszeg: tételek összege - kedvezmény + szállítási díj.
        public decimal TotalPrice { get; set; }

        public string Status { get; set; } = "Pending";

        // Szállítási és fizetési adatok
        public string CustomerName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string ShippingAddress { get; set; } = string.Empty;

        public string ShippingMethod { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        // Kupon és díjak a rendelés pillanatában
        public string CouponCode { get; set; } = string.Empty;

        public decimal DiscountAmount { get; set; }

        public decimal ShippingFee { get; set; }

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}
