using Microsoft.EntityFrameworkCore;
using SportsStore.Models;
using SportsStore.Services.Interfaces;
using SportsStore.Services.OrderStateMachine;

namespace SportsStore.Services
{
    public class OrderStateService : IOrderStateService
    {
        private readonly DB_Entities _db;
        private readonly INotificationService _notificationService;

        public OrderStateService(DB_Entities db, INotificationService notificationService)
        {
            _db = db;
            _notificationService = notificationService;
        }

        public async Task<OrderStateResult> ChangeStatusAsync(int orderId, OrderStatus targetStatus, string description = null, string updatedBy = null)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderID == orderId);
            if (order == null)
            {
                return OrderStateResult.Fail("Order not found.");
            }

            return await ChangeStatusAsync(order, targetStatus, description, updatedBy);
        }

        public async Task<OrderStateResult> ChangeStatusAsync(Order order, OrderStatus targetStatus, string description = null, string updatedBy = null)
        {
            if (_db.Entry(order).State == EntityState.Detached)
            {
                _db.Orders.Attach(order);
            }

            var currentStatus = order.Status;
            if (string.Equals(currentStatus, targetStatus.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                var hasTracking = await _db.OrderTrackings
                    .AnyAsync(t => t.OrderId == order.OrderID && t.IsCurrent);

                if (hasTracking)
                {
                    return OrderStateResult.Ok(targetStatus, "No state change needed.");
                }
            }

            var context = new OrderStateContext(_db, order);
            var result = await context.TransitionToAsync(targetStatus, description, updatedBy);

            if (result.Success && result.NewStatus == OrderStatus.Confirmed && _notificationService != null)
            {
                await _notificationService.SendOrderUpdateNotificationAsync(
                    order.OrderID,
                    OrderStatus.Confirmed,
                    "Đơn hàng của bạn đã được duyệt và sẽ được chuẩn bị giao!");
            }

            return result;
        }
    }
}
