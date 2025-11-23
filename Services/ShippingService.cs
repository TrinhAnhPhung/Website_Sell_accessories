using Microsoft.EntityFrameworkCore;
using SportsStore.Models;

namespace SportsStore.Services
{
    /// <summary>
    /// Service xử lý vận chuyển
    /// </summary>
    public interface IShippingService
    {
        Task<List<ShippingMethod>> GetActiveShippingMethodsAsync();
        Task<decimal> CalculateShippingCostAsync(int shippingMethodId, decimal orderValue, string destination);
        Task<string> CreateTrackingNumberAsync(int orderId);
        Task<bool> UpdateOrderTrackingAsync(int orderId, OrderStatus status, string description, string location = null);
    }

    public class ShippingService : IShippingService
    {
        private readonly DB_Entities _context;
        private readonly ILogger<ShippingService> _logger;

        public ShippingService(DB_Entities context, ILogger<ShippingService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<ShippingMethod>> GetActiveShippingMethodsAsync()
        {
            return await _context.ShippingMethods
                .Where(sm => sm.IsActive)
                .ToListAsync();
        }

        public async Task<decimal> CalculateShippingCostAsync(int shippingMethodId, decimal orderValue, string destination)
        {
            var shippingMethod = await _context.ShippingMethods.FindAsync(shippingMethodId);
            if (shippingMethod == null || !shippingMethod.IsActive)
                return 0;

            // Basic shipping calculation
            return 30000; // Default shipping fee
        }

        public async Task<string> CreateTrackingNumberAsync(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return string.Empty;

            // Generate unique tracking number
            var trackingNumber = $"MG{DateTime.Now:yyyyMMdd}{orderId:D6}{new Random().Next(100, 999)}";
            
            await _context.SaveChangesAsync();
            
            return trackingNumber;
        }

        public async Task<bool> UpdateOrderTrackingAsync(int orderId, OrderStatus status, string description, string location = null)
        {
            try
            {
                var order = await _context.Orders.FindAsync(orderId);
                if (order == null) return false;

                // Only update Status in Orders table (as it's the only column that exists)
                switch (status)
                {
                    case OrderStatus.Delivered:
                        order.Status = "Delivered";
                        break;
                    case OrderStatus.Shipped:
                        order.Status = "Shipped";
                        break;
                    case OrderStatus.Processing:
                        order.Status = "Processing";
                        break;
                    default:
                        order.Status = status.ToString();
                        break;
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order tracking for order {OrderId}", orderId);
                return false;
            }
        }
    }

    /// <summary>
    /// Order status enum
    /// </summary>
    public enum OrderStatus
    {
        Pending,
        Processing,
        Shipped,
        InTransit,
        OutForDelivery,
        Delivered,
        Cancelled,
        Returned
    }
}