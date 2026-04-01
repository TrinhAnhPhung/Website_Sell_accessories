using Microsoft.EntityFrameworkCore;
using SportsStore.Models;
using SportsStore.Services.Interfaces;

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
        private readonly IOrderStateService _orderStateService;

        public ShippingService(DB_Entities context, ILogger<ShippingService> logger, IOrderStateService orderStateService)
        {
            _context = context;
            _logger = logger;
            _orderStateService = orderStateService;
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

                var result = await _orderStateService.ChangeStatusAsync(
                    order,
                    status,
                    string.IsNullOrWhiteSpace(description) ? $"Move to {status}" : description,
                    location ?? "system");

                if (!result.Success)
                {
                    _logger.LogWarning("Invalid order state change for order {OrderId}: {Message}", orderId, result.Message);
                }

                return result.Success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating order tracking for order {OrderId}", orderId);
                return false;
            }
        }
    }
}
