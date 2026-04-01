using System.Threading;
using System.Threading.Tasks;
using SportsStore.Models;
using SportsStore.Services.Commands;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.Commands.Orders
{
    public record UpdateOrderStatusCommand(
        int OrderId,
        OrderStatus TargetStatus,
        string Description,
        string UpdatedBy) : ICommand<CommandResult>;

    public class UpdateOrderStatusCommandHandler : ICommandHandler<UpdateOrderStatusCommand, CommandResult>
    {
        private readonly IOrderStateService _orderStateService;

        public UpdateOrderStatusCommandHandler(IOrderStateService orderStateService)
        {
            _orderStateService = orderStateService;
        }

        public async Task<CommandResult> HandleAsync(UpdateOrderStatusCommand command, CancellationToken cancellationToken = default)
        {
            var result = await _orderStateService.ChangeStatusAsync(
                command.OrderId,
                command.TargetStatus,
                command.Description,
                command.UpdatedBy);

            return result.Success
                ? CommandResult.Ok(result.Message)
                : CommandResult.Fail(result.Message);
        }
    }
}
