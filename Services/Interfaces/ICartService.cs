using SportsStore.Models;
using SportsStore.Models.Entities;

namespace SportsStore.Services.Interfaces
{
    /// <summary>
    /// Service interface for shopping cart management
    /// </summary>
    public interface ICartService
    {
        /// <summary>
        /// Gets current user's cart
        /// </summary>
        Task<CartEntity> GetCartAsync(string sessionId);

        /// <summary>
        /// Adds item to cart
        /// </summary>
        Task<bool> AddToCartAsync(string sessionId, long productId, int quantity = 1);

        /// <summary>
        /// Updates cart item quantity
        /// </summary>
        Task<bool> UpdateCartItemAsync(string sessionId, long productId, int quantity);

        /// <summary>
        /// Removes item from cart
        /// </summary>
        Task<bool> RemoveFromCartAsync(string sessionId, long productId);

        /// <summary>
        /// Clears entire cart
        /// </summary>
        Task<bool> ClearCartAsync(string sessionId);

        /// <summary>
        /// Gets cart total amount
        /// </summary>
        Task<decimal> GetCartTotalAsync(string sessionId);

        /// <summary>
        /// Gets cart items count
        /// </summary>
        Task<int> GetCartItemsCountAsync(string sessionId);

        /// <summary>
        /// Validates cart items before checkout
        /// </summary>
        Task<bool> ValidateCartAsync(string sessionId);

        /// <summary>
        /// Merges guest cart with user cart on login
        /// </summary>
        Task<bool> MergeCartsAsync(string sessionId, long userId);
    }
}