using System.Threading;
using System.Threading.Tasks;
using SportsStore.Models;
using SportsStore.Services.Commands;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.Commands.Orders
{
    public record CancelOrderCommand(
        int OrderId,
        string Reason,
        string UpdatedBy) : ICommand<CommandResult>;

    public class CancelOrderCommandHandler : ICommandHandler<CancelOrderCommand, CommandResult>
    {
        private readonly IOrderStateService _orderStateService;

        public CancelOrderCommandHandler(IOrderStateService orderStateService)
        {
            _orderStateService = orderStateService;
        }

        public async Task<CommandResult> HandleAsync(CancelOrderCommand command, CancellationToken cancellationToken = default)
        {
            var result = await _orderStateService.ChangeStatusAsync(
                command.OrderId,
                OrderStatus.Cancelled,
                string.IsNullOrWhiteSpace(command.Reason) ? "Cancelled" : command.Reason,
                command.UpdatedBy);

            return result.Success
                ? CommandResult.Ok(result.Message)
                : CommandResult.Fail(result.Message);
        }
    }
}
