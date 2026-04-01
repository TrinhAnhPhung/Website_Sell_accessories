using SportsStore.Models;
using SportsStore.Services.OrderStateMachine;

namespace SportsStore.Services.Interfaces
{
    /// <summary>
    /// Contract cho State Pattern quản lý vòng đời đơn hàng.
    /// </summary>
    public interface IOrderStateService
    {
        Task<OrderStateResult> ChangeStatusAsync(int orderId, OrderStatus targetStatus, string description = null, string updatedBy = null);
        Task<OrderStateResult> ChangeStatusAsync(Order order, OrderStatus targetStatus, string description = null, string updatedBy = null);
    }
}
