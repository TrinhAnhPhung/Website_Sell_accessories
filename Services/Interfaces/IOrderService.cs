using SportsStore.Models;
using SportsStore.Models.Entities;

namespace SportsStore.Services.Interfaces
{
    /// <summary>
    /// Service interface for order management and checkout operations
    /// </summary>
    public interface IOrderService
    {
        /// <summary>
        /// Creates a new order from cart
        /// </summary>
        Task<(bool success, long orderId, string message)> CreateOrderAsync(
            string sessionId, 
            long? userId, 
            UserAddress shippingAddress, 
            PaymentMethod paymentMethod,
            ShippingMethod shippingMethod,
            string orderNotes = null);

        /// <summary>
        /// Gets order by ID
        /// </summary>
        Task<Order> GetOrderByIdAsync(long orderId);

        /// <summary>
        /// Gets user's order history
        /// </summary>
        Task<IEnumerable<Order>> GetUserOrdersAsync(long userId, int page = 1, int pageSize = 10);

        /// <summary>
        /// Updates order status
        /// </summary>
        Task<bool> UpdateOrderStatusAsync(long orderId, string status);

        /// <summary>
        /// Cancels an order
        /// </summary>
        Task<bool> CancelOrderAsync(long orderId, string reason = null);

        /// <summary>
        /// Gets all orders for admin
        /// </summary>
        Task<IEnumerable<Order>> GetAllOrdersAsync(string status = null, int page = 1, int pageSize = 20);

        /// <summary>
        /// Gets order tracking information
        /// </summary>
        Task<IEnumerable<OrderTracking>> GetOrderTrackingAsync(long orderId);

        /// <summary>
        /// Adds order tracking entry
        /// </summary>
        Task<bool> AddOrderTrackingAsync(long orderId, string status, string description, string location = null);

        /// <summary>
        /// Calculates order totals including shipping and taxes
        /// </summary>
        Task<(decimal subtotal, decimal shipping, decimal tax, decimal total)> CalculateOrderTotalAsync(
            string sessionId, 
            ShippingMethod shippingMethod,
            PaymentMethod paymentMethod,
            string discountCode = null);

        /// <summary>
        /// Validates checkout data
        /// </summary>
        Task<(bool isValid, List<string> errors)> ValidateCheckoutAsync(string sessionId, UserAddress address);
    }
}