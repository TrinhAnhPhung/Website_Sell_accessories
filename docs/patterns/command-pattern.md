# Hướng dẫn Command Pattern

## 🎯 Mục tiêu
Gói gọn mọi hành động nghiệp vụ (cập nhật trạng thái đơn, hủy đơn, hoàn tiền, gửi mail…) vào một `Command` bất biến. Controller chỉ cần khởi tạo command và giao cho `CommandDispatcher`, giúp code mỏng, dễ kiểm thử và bổ sung cross-cutting (logging, retry, validation) mà không phá kiến trúc.

## 🔧 Thành phần chính
| File | Vai trò |
|------|---------|
| Services/Commands/ICommand.cs | Marker interface gắn kết command với kiểu kết quả `TResult`. |
| Services/Commands/ICommandHandler.cs | Hợp đồng xử lý command: `Task<TResult> HandleAsync(...)`. |
| Services/Commands/CommandDispatcher.cs | Bộ điều phối, lấy handler tương ứng từ DI container và ủy quyền thực thi. |
| Services/Commands/Orders/UpdateOrderStatusCommand.cs | Ví dụ cụ thể cho nghiệp vụ đổi trạng thái đơn hàng, sử dụng `IOrderStateService`. |
| Services/Commands/CommandResult.cs *(nếu chưa có hãy tạo)* | Kết quả chuẩn hóa gồm `Success`, `Message`, dữ liệu phụ. |

## 🔁 Quy trình thực thi
1. **Định nghĩa command**: tạo `record` kế thừa `ICommand<TResult>` chỉ chứa dữ liệu cần thiết.
2. **Viết handler**: implement `ICommandHandler<TCommand, TResult>`, inject service/domain context.
3. **Đăng ký DI**: `AddScoped<ICommandHandler<UpdateOrderStatusCommand, CommandResult>, UpdateOrderStatusCommandHandler>();` và `AddScoped<ICommandDispatcher, CommandDispatcher>();` trong `Program.cs`.
4. **Gửi command**: tại controller/service gọi `await _dispatcher.SendAsync(command);` thay vì gọi service trực tiếp.
5. **Dispatcher** tự động tìm handler, gọi `HandleAsync`, trả về `CommandResult` cho lớp gọi.

## 🧩 Ví dụ chi tiết
### 1. Định nghĩa command
```csharp
// Services/Commands/Orders/UpdateOrderStatusCommand.cs
public record UpdateOrderStatusCommand(
    int OrderId,
    OrderStatus TargetStatus,
    string Description,
    string UpdatedBy
) : ICommand<CommandResult>;
```

### 2. Handler
```csharp
public class UpdateOrderStatusCommandHandler : ICommandHandler<UpdateOrderStatusCommand, CommandResult>
{
    private readonly IOrderStateService _orderStateService;

    public UpdateOrderStatusCommandHandler(IOrderStateService orderStateService)
        => _orderStateService = orderStateService;

    public async Task<CommandResult> HandleAsync(UpdateOrderStatusCommand command, CancellationToken token)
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
```

### 3. Đăng ký trong Program.cs
```csharp
builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
builder.Services.AddScoped<ICommandHandler<UpdateOrderStatusCommand, CommandResult>, UpdateOrderStatusCommandHandler>();
```

### 4. Sử dụng trong controller
```csharp
public class AdminController : Controller
{
    private readonly ICommandDispatcher _dispatcher;

    public AdminController(ICommandDispatcher dispatcher)
        => _dispatcher = dispatcher;

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int orderId, OrderStatus status, string note)
    {
        var command = new UpdateOrderStatusCommand(orderId, status, note, User.Identity?.Name ?? "system");
        var result = await _dispatcher.SendAsync<UpdateOrderStatusCommand, CommandResult>(command);

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction("Detail", new { orderId });
        }

        TempData["Success"] = result.Message;
        return RedirectToAction("Detail", new { orderId });
    }
}
```

## ✅ Checklist sử dụng
- [ ] Command là bất biến (`record`) để log/ký lại dễ dàng.
- [ ] Luôn trả về `CommandResult` hoặc kiểu domain rõ ràng, tránh throw exception không kiểm soát.
- [ ] Gom nhóm command theo module (Orders, Payments, Inventory…).
- [ ] Handler chỉ làm một việc; nếu logic quá lớn hãy bóc tách sang service khác.
- [ ] Viết unit test cho từng handler bằng cách mock dependency.

## 🚀 Mở rộng
- **Command mới**: tạo file trong thư mục module tương ứng + handler + đăng ký DI.
- **Không có kết quả**: dùng `ICommand<Unit>` (có thể lấy `Unit` từ `MediatR` hoặc tự tạo struct rỗng).
- **Cross-cutting**: tạo decorator triển khai `ICommandHandler<TCommand,TResult>` để log, validate, retry. Đăng ký decorator trước handler trong DI container.

## 🧪 Gợi ý kiểm thử
```csharp
[Fact]
public async Task Handler_Returns_Fail_When_Service_Fails()
{
    // Arrange
    var orderState = Substitute.For<IOrderStateService>();
    orderState.ChangeStatusAsync(Arg.Any<int>(), Arg.Any<OrderStatus>(), Arg.Any<string>(), Arg.Any<string>())
        .Returns(new OrderStateResult { Success = false, Message = "Không hợp lệ" });

    var handler = new UpdateOrderStatusCommandHandler(orderState);
    var command = new UpdateOrderStatusCommand(1, OrderStatus.Cancelled, "", "tester");

    // Act
    var result = await handler.HandleAsync(command, CancellationToken.None);

    // Assert
    result.Success.Should().BeFalse();
    result.Message.Should().Be("Không hợp lệ");
}
```
- Dùng `NSubstitute/Moq` để mô phỏng service phụ thuộc.
- Test tích hợp: đăng ký `CommandDispatcher` + handler trong `ServiceCollection`, gửi command thật và kiểm tra handler được gọi.

## 📌 Lợi ích đạt được
- Controller/service gọn gàng, chỉ biết tạo command và gọi dispatcher.
- Dễ thêm pipeline (logging, metrics) bằng cách wrap handler.
- Có thể tái sử dụng command trong background job hoặc message queue mà không cần viết lại logic.
