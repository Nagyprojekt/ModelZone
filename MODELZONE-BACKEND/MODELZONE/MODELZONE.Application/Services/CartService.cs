
using MODELZONE.Application.DTOs.Cart;
using MODELZONE.Application.Interfaces.Repositories;
using MODELZONE.Application.Interfaces.Services;
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Services
{
    public class CartService : ICartService
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;

        public CartService(
            ICartRepository cartRepository,
            IProductRepository productRepository)
        {
            _cartRepository = cartRepository;
            _productRepository = productRepository;
        }

        public async Task<CartDto> GetCartAsync(int userId)
        {
            var cart = await _cartRepository.GetCartByUserIdAsync(userId);

            if (cart == null)
            {
                return new CartDto
                {
                    UserId = userId
                };
            }

            return MapToDto(cart);
        }

        public async Task<CartDto> AddToCartAsync(int userId, AddToCartDto dto)
        {
            var product = await _productRepository.GetByIdAsync(dto.ProductId);

            if (product == null)
            {
                throw new KeyNotFoundException("A termék nem található.");
            }

            if (product.IsDisabled || product.Stock <= 0)
            {
                throw new InvalidOperationException(
                    $"A(z) {product.Name} termék jelenleg nem rendelhető.");
            }

            var cart = await _cartRepository.GetCartByUserIdAsync(userId);

            if (cart == null)
            {
                cart = await _cartRepository.CreateCartAsync(new Cart
                {
                    UserId = userId
                });
            }

            var existingItem = await _cartRepository.GetCartItemAsync(
                cart.Id,
                dto.ProductId);

            var newQuantity = (existingItem?.Quantity ?? 0) + dto.Quantity;

            if (newQuantity > product.Stock)
            {
                throw new InvalidOperationException(
                    $"A(z) {product.Name} termékből legfeljebb {product.Stock} db rendelhető.");
            }

            if (existingItem != null)
            {
                existingItem.Quantity = newQuantity;

                await _cartRepository.UpdateCartItemAsync(existingItem);
            }
            else
            {
                await _cartRepository.AddCartItemAsync(new CartItem
                {
                    CartId = cart.Id,
                    ProductId = dto.ProductId,
                    Quantity = dto.Quantity
                });
            }

            return await GetCartAsync(userId);
        }

        public async Task<CartDto> UpdateCartItemAsync(
            int userId,
            int cartItemId,
            UpdateCartItemDto dto)
        {
            var cart = await _cartRepository.GetCartByUserIdAsync(userId);

            if (cart == null)
            {
                throw new KeyNotFoundException("A kosár nem található.");
            }

            var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);

            if (item == null)
            {
                throw new KeyNotFoundException("A kosárelem nem található.");
            }

            if (item.Product != null && dto.Quantity > item.Product.Stock)
            {
                throw new InvalidOperationException(
                    $"A(z) {item.Product.Name} termékből legfeljebb {item.Product.Stock} db rendelhető.");
            }

            item.Quantity = dto.Quantity;

            await _cartRepository.UpdateCartItemAsync(item);

            return await GetCartAsync(userId);
        }

        public async Task<CartDto> RemoveCartItemAsync(
            int userId,
            int cartItemId)
        {
            var cart = await _cartRepository.GetCartByUserIdAsync(userId);

            if (cart == null)
            {
                throw new KeyNotFoundException("A kosár nem található.");
            }

            var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);

            if (item == null)
            {
                throw new KeyNotFoundException("A kosárelem nem található.");
            }

            await _cartRepository.DeleteCartItemAsync(item);

            return await GetCartAsync(userId);
        }

        public async Task ClearCartAsync(int userId)
        {
            var cart = await _cartRepository.GetCartByUserIdAsync(userId);

            if (cart != null)
            {
                await _cartRepository.DeleteCartAsync(cart);
            }
        }

        private static CartDto MapToDto(Cart cart)
        {
            return new CartDto
            {
                Id = cart.Id,
                UserId = cart.UserId,
                Items = cart.Items.Select(item => new CartItemDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    ProductName = item.Product?.Name ?? string.Empty,
                    Price = item.Product?.Price ?? 0,
                    Quantity = item.Quantity
                }).ToList()
            };
        }
    }
}
