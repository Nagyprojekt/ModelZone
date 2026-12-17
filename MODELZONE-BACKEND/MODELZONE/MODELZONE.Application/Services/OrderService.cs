
using MODELZONE.Application.DTOs.Order;
using MODELZONE.Application.Repositories;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Domain.Entities;
using MODELZONE.Application.Interfaces.Services;

namespace MODELZONE.Application.Services
{
    public class OrderService : IOrderService
    {
        // A frontend ezeket az értékeket küldi a pénztárban.
        public static readonly string[] ShippingMethods = { "Házhozszállítás", "Csomagpont" };
        public static readonly string[] PaymentMethods = { "Bankkártya", "Utánvét", "Átutalás" };

        private static readonly string[] AllowedStatuses =
        {
            "Pending",
            "Processing",
            "Shipped",
            "Delivered",
            "Cancelled"
        };

        private readonly IOrderRepository _orderRepository;
        private readonly ICartRepository _cartRepository;
        private readonly ICouponRepository _couponRepository;
        private readonly ISettingsRepository _settingsRepository;

        public OrderService(
            IOrderRepository orderRepository,
            ICartRepository cartRepository,
            ICouponRepository couponRepository,
            ISettingsRepository settingsRepository)
        {
            _orderRepository = orderRepository;
            _cartRepository = cartRepository;
            _couponRepository = couponRepository;
            _settingsRepository = settingsRepository;
        }

        public async Task<OrderQuoteDto> GetQuoteAsync(int userId, string? couponCode)
        {
            var cart = await _cartRepository.GetCartByUserIdAsync(userId);

            var pricing = await CalculatePricingAsync(cart, couponCode);

            return new OrderQuoteDto
            {
                Subtotal = pricing.Subtotal,
                Discount = pricing.Discount,
                ShippingFee = pricing.ShippingFee,
                Total = pricing.Total,
                CouponCode = pricing.Coupon?.Code ?? string.Empty,
                CouponMessage = pricing.CouponMessage
            };
        }

        public async Task<OrderDto> CreateOrderAsync(
            int userId,
            string userEmail,
            CreateOrderDto dto)
        {
            if (!dto.ConfirmOrder)
                throw new InvalidOperationException("A rendelést meg kell erősíteni.");

            if (!ShippingMethods.Contains(dto.ShippingMethod))
                throw new InvalidOperationException("Érvénytelen szállítási mód.");

            if (!PaymentMethods.Contains(dto.PaymentMethod))
                throw new InvalidOperationException("Érvénytelen fizetési mód.");

            Order? createdOrder = null;

            await _orderRepository.ExecuteInTransactionAsync(async () =>
            {
                var cart = await _cartRepository.GetCartByUserIdAsync(userId);

                if (cart == null || !cart.Items.Any())
                    throw new InvalidOperationException("A kosár üres.");

                var pricing = await CalculatePricingAsync(cart, dto.CouponCode);

                // Ha kuponkódot adtak meg, de nem használható, nem adjuk le csendben
                // kedvezmény nélkül a rendelést.
                if (pricing.CouponMessage != null)
                    throw new InvalidOperationException(pricing.CouponMessage);

                var order = new Order
                {
                    UserId = userId,
                    UserEmail = userEmail,
                    OrderDate = DateTime.UtcNow,
                    Status = "Pending",
                    CustomerName = dto.CustomerName.Trim(),
                    Phone = dto.Phone.Trim(),
                    ShippingAddress = dto.ShippingAddress.Trim(),
                    ShippingMethod = dto.ShippingMethod,
                    PaymentMethod = dto.PaymentMethod,
                    Note = dto.Note?.Trim() ?? string.Empty,
                    CouponCode = pricing.Coupon?.Code ?? string.Empty,
                    DiscountAmount = pricing.Discount,
                    ShippingFee = pricing.ShippingFee,
                    TotalPrice = pricing.Total
                };

                foreach (var cartItem in cart.Items)
                {
                    if (cartItem.Product == null)
                        throw new InvalidOperationException("A termék nem található.");

                    var product = cartItem.Product;

                    if (product.IsDisabled)
                    {
                        throw new InvalidOperationException(
                            $"A(z) {product.Name} termék jelenleg nem rendelhető.");
                    }

                    if (cartItem.Quantity <= 0 || product.Stock < cartItem.Quantity)
                    {
                        throw new InvalidOperationException(
                            $"Nincs elegendő készlet ebből a termékből: {product.Name}");
                    }

                    order.Items.Add(new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Price = product.Price,
                        Quantity = cartItem.Quantity
                    });

                    product.Stock -= cartItem.Quantity;
                }

                await _orderRepository.AddAsync(order);
                await _orderRepository.SaveChangesAsync();

                if (pricing.Coupon != null)
                {
                    pricing.Coupon.UsedCount += 1;
                    _couponRepository.Update(pricing.Coupon);
                }

                await _cartRepository.DeleteCartAsync(cart);

                createdOrder = order;
            });

            return MapToDto(createdOrder!);
        }

        public async Task<List<OrderDto>> GetMyOrdersAsync(int userId)
        {
            var orders = await _orderRepository.GetByUserIdAsync(userId);
            return orders.Select(MapToDto).ToList();
        }

        public async Task<List<OrderDto>> GetAllOrdersAsync()
        {
            var orders = await _orderRepository.GetAllAsync();
            return orders.Select(MapToDto).ToList();
        }

        public async Task<OrderDto?> GetOrderByIdAsync(int orderId)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);

            if (order == null)
                return null;

            return MapToDto(order);
        }

        public async Task<bool> UpdateOrderStatusAsync(
            int orderId,
            UpdateOrderStatusDto dto)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);

            if (order == null)
                return false;

            if (!AllowedStatuses.Contains(dto.Status))
                throw new InvalidOperationException(
                    "Érvénytelen rendelési státusz.");

            if (order.Status == "Cancelled" && dto.Status != "Cancelled")
            {
                throw new InvalidOperationException(
                    "A lemondott rendelés státusza már nem módosítható.");
            }

            if (order.Status != "Cancelled" && dto.Status == "Cancelled")
            {
                foreach (var item in order.Items)
                {
                    if (item.Product == null)
                    {
                        throw new InvalidOperationException(
                            "A rendelés egyik terméke nem található.");
                    }

                    item.Product.Stock += item.Quantity;
                }
            }

            order.Status = dto.Status;

            await _orderRepository.UpdateAsync(order);
            await _orderRepository.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteOrderAsync(int orderId)
        {
            var order = await _orderRepository.GetByIdAsync(orderId);

            if (order == null)
                return false;

            // A készlet csak lemondáskor kerül vissza, ezért a folyamatban lévő
            // rendelés törlése elrontaná a készletet.
            if (order.Status != "Cancelled" && order.Status != "Delivered")
            {
                throw new InvalidOperationException(
                    "Rendelés csak lemondott vagy teljesített állapotban törölhető.");
            }

            await _orderRepository.DeleteAsync(order);

            return true;
        }

        // ---- Árazás ----

        private sealed class Pricing
        {
            public decimal Subtotal { get; init; }
            public decimal Discount { get; init; }
            public decimal ShippingFee { get; init; }
            public decimal Total { get; init; }
            public Coupon? Coupon { get; init; }
            public string? CouponMessage { get; init; }
        }

        private async Task<Pricing> CalculatePricingAsync(Cart? cart, string? couponCode)
        {
            var subtotal = cart == null
                ? 0m
                : cart.Items.Sum(item => (item.Product?.Price ?? 0m) * item.Quantity);

            var settings = await _settingsRepository.GetAsync();

            Coupon? coupon = null;
            string? couponMessage = null;

            var code = (couponCode ?? string.Empty).Trim().ToUpperInvariant();

            if (code.Length > 0)
            {
                var found = await _couponRepository.GetByCodeAsync(code);

                if (found == null || !found.IsActive)
                {
                    couponMessage = "Érvénytelen vagy inaktív kuponkód.";
                }
                else
                {
                    coupon = found;
                }
            }

            var discount = coupon == null ? 0m : CalculateDiscount(coupon, subtotal);
            var afterDiscount = subtotal - discount;

            var shipping = subtotal <= 0 || afterDiscount >= settings.FreeShippingFrom
                ? 0m
                : settings.ShippingFee;

            return new Pricing
            {
                Subtotal = subtotal,
                Discount = discount,
                ShippingFee = shipping,
                Total = afterDiscount + shipping,
                Coupon = coupon,
                CouponMessage = couponMessage
            };
        }

        private static decimal CalculateDiscount(Coupon coupon, decimal subtotal)
        {
            var discount = coupon.Type == Coupon.TypePercent
                ? Math.Round(subtotal * coupon.Value / 100m, 0, MidpointRounding.AwayFromZero)
                : coupon.Value;

            return Math.Min(subtotal, discount);
        }

        private static OrderDto MapToDto(Order order)
        {
            return new OrderDto
            {
                Id = order.Id,
                UserId = order.UserId,
                UserEmail = order.UserEmail,
                OrderDate = DateTime.SpecifyKind(order.OrderDate, DateTimeKind.Utc),
                TotalPrice = order.TotalPrice,
                Status = order.Status,
                CustomerName = order.CustomerName,
                Phone = order.Phone,
                ShippingAddress = order.ShippingAddress,
                ShippingMethod = order.ShippingMethod,
                PaymentMethod = order.PaymentMethod,
                Note = order.Note,
                CouponCode = order.CouponCode,
                DiscountAmount = order.DiscountAmount,
                ShippingFee = order.ShippingFee,

                Items = order.Items.Select(item => new OrderItemDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.ProductName,
                    Price = item.Price,
                    Quantity = item.Quantity
                }).ToList()
            };
        }
    }
}
