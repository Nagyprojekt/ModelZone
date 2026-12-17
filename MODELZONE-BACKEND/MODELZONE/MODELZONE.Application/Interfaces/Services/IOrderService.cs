using MODELZONE.Application.DTOs.Order;

namespace MODELZONE.Application.Interfaces.Services
{
    public interface IOrderService
    {
        // A kosár árazása a pénztárhoz (kuponnal és szállítási díjjal)
        Task<OrderQuoteDto> GetQuoteAsync(int userId, string? couponCode);

        Task<OrderDto> CreateOrderAsync(int userId, string userEmail, CreateOrderDto dto);

        Task<List<OrderDto>> GetMyOrdersAsync(int userId);

        Task<List<OrderDto>> GetAllOrdersAsync();

        Task<OrderDto?> GetOrderByIdAsync(int orderId);

        Task<bool> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusDto dto);

        // Csak lemondott vagy teljesített rendelés törölhető. false: nincs ilyen rendelés.
        Task<bool> DeleteOrderAsync(int orderId);
    }
}
