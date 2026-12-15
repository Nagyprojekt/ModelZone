
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MODELZONE.Application.DTOs.Order;
using MODELZONE.Application.Interfaces.Services;

namespace MODELZONE.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        private int GetUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }

        // A kosár árazása a pénztárhoz: részösszeg, kupon, szállítás, végösszeg
        [HttpGet("quote")]
        public async Task<IActionResult> GetQuote([FromQuery] string? couponCode)
        {
            var quote = await _orderService.GetQuoteAsync(GetUserId(), couponCode);

            return Ok(quote);
        }

        // Rendelés leadása a saját kosárból
        [HttpPost]
        public async Task<IActionResult> CreateOrder(CreateOrderDto dto)
        {
            try
            {
                var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

                var order = await _orderService.CreateOrderAsync(GetUserId(), email, dto);

                return CreatedAtAction(
                    nameof(GetOrderById),
                    new { orderId = order.Id },
                    order);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Saját rendelések lekérése
        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var orders = await _orderService.GetMyOrdersAsync(GetUserId());

            return Ok(orders);
        }

        // Összes rendelés lekérése - csak Admin
        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllOrders()
        {
            var orders = await _orderService.GetAllOrdersAsync();

            return Ok(orders);
        }

        // Egy rendelés lekérése
        [HttpGet("{orderId:int}")]
        public async Task<IActionResult> GetOrderById(int orderId)
        {
            var order = await _orderService.GetOrderByIdAsync(orderId);

            if (order == null)
            {
                return NotFound(new { message = "A rendelés nem található." });
            }

            if (order.UserId != GetUserId() && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return Ok(order);
        }

        // Rendelés státuszának módosítása - csak Admin
        [HttpPut("{orderId:int}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateOrderStatus(
            int orderId,
            UpdateOrderStatusDto dto)
        {
            try
            {
                var result = await _orderService.UpdateOrderStatusAsync(orderId, dto);

                if (!result)
                {
                    return NotFound(new { message = "A rendelés nem található." });
                }

                return Ok(new { message = "A rendelés státusza sikeresen módosult." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // Rendelés törlése - csak Admin, csak lemondott vagy teljesített rendelés
        [HttpDelete("{orderId:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteOrder(int orderId)
        {
            try
            {
                var result = await _orderService.DeleteOrderAsync(orderId);

                if (!result)
                {
                    return NotFound(new { message = "A rendelés nem található." });
                }

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
