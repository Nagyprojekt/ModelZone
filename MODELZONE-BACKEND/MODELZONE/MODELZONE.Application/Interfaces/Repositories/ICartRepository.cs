
using MODELZONE.Domain.Entities;

namespace MODELZONE.Application.Interfaces.Repositories
{
    public interface ICartRepository
    {
        Task<Cart?> GetCartByUserIdAsync(int userId);

        Task<Cart> CreateCartAsync(Cart cart);

        Task UpdateCartAsync(Cart cart);

        Task DeleteCartAsync(Cart cart);

        Task<CartItem?> GetCartItemAsync(int cartId, int productId);

        Task<CartItem> AddCartItemAsync(CartItem cartItem);

        Task UpdateCartItemAsync(CartItem cartItem);

        Task DeleteCartItemAsync(CartItem cartItem);
    }
}
