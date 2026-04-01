using SportsStore.Models;

namespace SportsStore.Services.OrderStateMachine
{
    public class OrderStateResult
    {
        private OrderStateResult(bool success, OrderStatus? status, string message)
        {
            Success = success;
            NewStatus = status;
            Message = message;
        }

        public bool Success { get; }
        public OrderStatus? NewStatus { get; }
        public string Message { get; }

        public static OrderStateResult Ok(OrderStatus status, string message = null)
            => new OrderStateResult(true, status, message ?? $"Moved to {status}");

        public static OrderStateResult Fail(string message)
            => new OrderStateResult(false, null, message);
    }
}
