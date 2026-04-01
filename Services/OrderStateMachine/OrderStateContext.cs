using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SportsStore.Models;

namespace SportsStore.Services.OrderStateMachine
{
    public interface IOrderState
    {
        OrderStatus Status { get; }
        IEnumerable<OrderStatus> AllowedTransitions { get; }
        Task<OrderStateResult> TransitionToAsync(OrderStateContext context, OrderStatus targetStatus, string description = null, string updatedBy = null);
    }

    public abstract class OrderStateBase : IOrderState
    {
        public abstract OrderStatus Status { get; }

        protected abstract IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions { get; }

        public IEnumerable<OrderStatus> AllowedTransitions => TransitionDescriptions.Keys;

        public Task<OrderStateResult> TransitionToAsync(OrderStateContext context, OrderStatus targetStatus, string description = null, string updatedBy = null)
        {
            if (!TransitionDescriptions.TryGetValue(targetStatus, out var defaultDescription))
            {
                return Task.FromResult(OrderStateResult.Fail($"Transition from {Status} to {targetStatus} is not allowed."));
            }

            var note = string.IsNullOrWhiteSpace(description) ? defaultDescription : description;
            return context.MoveToAsync(targetStatus, note, updatedBy);
        }
    }

    public class OrderStateContext
    {
        private readonly DB_Entities _db;
        private readonly Order _order;

        public OrderStateContext(DB_Entities db, Order order)
        {
            _db = db;
            _order = order;
            State = OrderStateFactory.FromStatusString(order.Status);
        }

        public IOrderState State { get; private set; }

        public Task<OrderStateResult> TransitionToAsync(OrderStatus targetStatus, string description = null, string updatedBy = null)
            => State.TransitionToAsync(this, targetStatus, description, updatedBy);

        internal async Task<OrderStateResult> MoveToAsync(OrderStatus targetStatus, string description, string updatedBy)
        {
            // mark previous tracking rows as not current
            var currentTrackings = _db.OrderTrackings
                .Where(t => t.OrderId == _order.OrderID && t.IsCurrent);

            await currentTrackings.ForEachAsync(t => t.IsCurrent = false);

            _order.Status = targetStatus.ToString();

            _db.OrderTrackings.Add(new OrderTracking
            {
                OrderId = _order.OrderID,
                Status = targetStatus,
                Description = string.IsNullOrWhiteSpace(description) ? $"Moved to {targetStatus}" : description,
                UpdatedBy = string.IsNullOrWhiteSpace(updatedBy) ? "system" : updatedBy,
                UpdatedDate = DateTime.Now,
                IsCurrent = true
            });

            State = OrderStateFactory.Create(targetStatus);

            await _db.SaveChangesAsync();
            return OrderStateResult.Ok(targetStatus, description);
        }
    }

    public static class OrderStateFactory
    {
        private static readonly Dictionary<string, OrderStatus> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            { "Paid", OrderStatus.Confirmed },
            { "Processing", OrderStatus.Processing },
            { "Prepared", OrderStatus.Preparing }
        };

        public static IOrderState FromStatusString(string status)
        {
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (Enum.TryParse<OrderStatus>(status, true, out var parsed))
                {
                    return Create(parsed);
                }

                if (Aliases.TryGetValue(status, out var mapped))
                {
                    return Create(mapped);
                }
            }

            return new PendingState();
        }

        public static IOrderState Create(OrderStatus status) => status switch
        {
            OrderStatus.Pending => new PendingState(),
            OrderStatus.Confirmed => new ConfirmedState(),
            OrderStatus.Processing => new ProcessingState(),
            OrderStatus.Preparing => new ProcessingState(),
            OrderStatus.Shipped => new ShippedState(),
            OrderStatus.InTransit => new InTransitState(),
            OrderStatus.OutForDelivery => new OutForDeliveryState(),
            OrderStatus.Delivered => new DeliveredState(),
            OrderStatus.Cancelled => new CancelledState(),
            OrderStatus.Returned => new ReturnedState(),
            OrderStatus.Refunded => new RefundedState(),
            _ => new PendingState()
        };
    }

    internal sealed class PendingState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Confirmed, "Payment confirmed" },
                { OrderStatus.Processing, "Order is being prepared" },
                { OrderStatus.Cancelled, "Order cancelled while pending" }
            };

        public override OrderStatus Status => OrderStatus.Pending;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class ConfirmedState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Processing, "Order moved to processing" },
                { OrderStatus.Cancelled, "Order cancelled after confirmation" }
            };

        public override OrderStatus Status => OrderStatus.Confirmed;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class ProcessingState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Shipped, "Handed over to carrier" },
                { OrderStatus.Cancelled, "Order cancelled during processing" }
            };

        public override OrderStatus Status => OrderStatus.Processing;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class ShippedState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.InTransit, "Package in transit" },
                { OrderStatus.Delivered, "Delivered directly" }
            };

        public override OrderStatus Status => OrderStatus.Shipped;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class InTransitState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.OutForDelivery, "Out for delivery" },
                { OrderStatus.Delivered, "Delivered" }
            };

        public override OrderStatus Status => OrderStatus.InTransit;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class OutForDeliveryState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Delivered, "Delivered to customer" },
                { OrderStatus.Returned, "Returned to sender" }
            };

        public override OrderStatus Status => OrderStatus.OutForDelivery;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class DeliveredState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Returned, "Customer returned order" }
            };

        public override OrderStatus Status => OrderStatus.Delivered;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class CancelledState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>();

        public override OrderStatus Status => OrderStatus.Cancelled;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class ReturnedState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>
            {
                { OrderStatus.Refunded, "Refund issued" }
            };

        public override OrderStatus Status => OrderStatus.Returned;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }

    internal sealed class RefundedState : OrderStateBase
    {
        private static readonly IReadOnlyDictionary<OrderStatus, string> Transitions =
            new Dictionary<OrderStatus, string>();

        public override OrderStatus Status => OrderStatus.Refunded;
        protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => Transitions;
    }
}
