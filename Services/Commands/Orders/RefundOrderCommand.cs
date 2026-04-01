using System.Threading;
using System.Threading.Tasks;
using SportsStore.Models;
using SportsStore.Services.Commands;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.Commands.Orders
{
    public record RefundOrderCommand(
        int OrderId,
        string Reason,
        string UpdatedBy) : ICommand<CommandResult>;

    public class RefundOrderCommandHandler : ICommandHandler<RefundOrderCommand, CommandResult>
    {
        private readonly IOrderStateService _orderStateService;

        public RefundOrderCommandHandler(IOrderStateService orderStateService)
        {
            _orderStateService = orderStateService;
        }

        public async Task<CommandResult> HandleAsync(RefundOrderCommand command, CancellationToken cancellationToken = default)
        {
            var result = await _orderStateService.ChangeStatusAsync(
                command.OrderId,
                OrderStatus.Refunded,
                string.IsNullOrWhiteSpace(command.Reason) ? "Refunded" : command.Reason,
                command.UpdatedBy);

            return result.Success
                ? CommandResult.Ok(result.Message)
                : CommandResult.Fail(result.Message);
        }
    }
}
