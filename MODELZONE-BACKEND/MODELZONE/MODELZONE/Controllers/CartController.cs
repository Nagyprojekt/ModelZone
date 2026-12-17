
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MODELZONE.Application.DTOs.Cart;
using MODELZONE.Application.Interfaces.Services;

namespace MODELZONE.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        private int GetUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId) || !int.TryParse(userId, out int id))
            {
                throw new UnauthorizedAccessException("Érvénytelen felhasználó.");
            }

            return id;
        }

        // A szolgáltatás hibáit érthető HTTP-válaszra fordítja.
        private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
        {
            try
            {
                return await action();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            var cart = await _cartService.GetCartAsync(GetUserId());
            return Ok(cart);
        }

        [HttpPost("items")]
        public Task<IActionResult> AddToCart(AddToCartDto dto)
        {
            return ExecuteAsync(async () =>
            {
                var cart = await _cartService.AddToCartAsync(GetUserId(), dto);
                return Ok(cart);
            });
        }

        [HttpPut("items/{cartItemId}")]
        public Task<IActionResult> UpdateCartItem(
            int cartItemId,
            UpdateCartItemDto dto)
        {
            return ExecuteAsync(async () =>
            {
                var cart = await _cartService.UpdateCartItemAsync(
                    GetUserId(),
                    cartItemId,
                    dto);

                return Ok(cart);
            });
        }

        [HttpDelete("items/{cartItemId}")]
        public Task<IActionResult> RemoveCartItem(int cartItemId)
        {
            return ExecuteAsync(async () =>
            {
                var cart = await _cartService.RemoveCartItemAsync(
                    GetUserId(),
                    cartItemId);

                return Ok(cart);
            });
        }

        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            await _cartService.ClearCartAsync(GetUserId());
            return NoContent();
        }
    }
}
