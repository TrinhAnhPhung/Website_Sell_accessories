# Hướng dẫn State Pattern

## 🎯 Mục tiêu
Đóng gói từng giai đoạn của vòng đời đơn hàng (Pending, Confirmed, Shipping, Completed, Cancelled…) thành các lớp trạng thái riêng để kiểm soát lộ trình chuyển đổi, ghi chú và side-effect tại một nơi duy nhất.

## 📁 Cấu trúc thư mục & mã nguồn
| Đường dẫn | Vai trò |
|-----------|---------|
| Services/OrderStateMachine/OrderStateContext.cs | Chứa context, lớp cơ sở `OrderStateBase` và các state cụ thể. |
| Services/Interfaces/IOrderStateService.cs | Service được controller/command gọi để thay đổi trạng thái. |
| Models/Order.cs, Models/OrderTracking.cs | Lưu trạng thái hiện tại và lịch sử chuyển đổi. |
| Services/OrderStateMachine/OrderStateFactory.cs | Tạo instance state tương ứng từ chuỗi trạng thái đang lưu. |
| Services/Commands/Orders/*.cs | Các command như `UpdateOrderStatusCommand` gọi đến `IOrderStateService`. |

## ⚙️ Quy trình thực thi
1. Controller/handler gửi `UpdateOrderStatusCommand`.
2. `IOrderStateService.ChangeStatusAsync` tải `Order`, tạo `OrderStateContext` (kèm `DB_Entities`).
3. Context xác định state hiện tại thông qua `OrderStateFactory.FromStatusString(order.Status)`.
4. Khi gọi `TransitionToAsync`, state hiện tại kiểm tra `AllowedTransitions`, tạo mô tả (`OrderTracking.Description`) và gọi `MoveToAsync` để cập nhật DB.
5. Service trả về `OrderStateResult` chứa `Success`, `Message`, trạng thái mới để UI hiển thị.

## 🧩 Ví dụ mã
```csharp
// Services/OrderStateMachine/OrderStateBase.cs (rút gọn)
public abstract class OrderStateBase
{
    protected readonly OrderStateContext Context;
    protected OrderStateBase(OrderStateContext context) => Context = context;

    public abstract OrderStatus Status { get; }
    protected abstract IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions { get; }

    public virtual bool CanTransitionTo(OrderStatus next) => TransitionDescriptions.ContainsKey(next);

    public async Task<OrderStateResult> TransitionToAsync(OrderStatus next, string? note)
    {
        if (!CanTransitionTo(next))
            return OrderStateResult.Fail($"Không thể chuyển {Status} sang {next}");

        var description = note ?? TransitionDescriptions[next];
        await Context.MoveToAsync(next, description);
        return OrderStateResult.Ok(next, description);
    }
}
```

```csharp
// Services/OrderStateMachine/States/ConfirmedState.cs
public sealed class ConfirmedState : OrderStateBase
{
    public ConfirmedState(OrderStateContext context) : base(context) { }

    public override OrderStatus Status => OrderStatus.Confirmed;

    protected override IReadOnlyDictionary<OrderStatus, string> TransitionDescriptions => new Dictionary<OrderStatus, string>
    {
        [OrderStatus.Shipping] = "Đơn đã xác nhận và chuyển cho đơn vị vận chuyển",
        [OrderStatus.Cancelled] = "Khách yêu cầu hủy khi chưa giao"
    };
}
```

```csharp
// Services/OrderStateMachine/OrderStateContext.cs (rút gọn)
public async Task MoveToAsync(OrderStatus next, string description)
{
    var order = await _db.Orders.FindAsync(_orderId) ?? throw new InvalidOperationException("Order not found");
    order.Status = next;
    _db.OrderTrackings.Add(new OrderTracking
    {
        OrderId = _orderId,
        Status = next,
        Description = description,
        ChangedBy = _currentUser,
        ChangedAt = DateTime.UtcNow
    });
    await _db.SaveChangesAsync();
}
```

## ✅ Checklist triển khai
- [ ] Không thao tác trực tiếp trường `Order.Status` trong controller; luôn đi qua `IOrderStateService`.
- [ ] Thêm state mới = tạo lớp mới kế thừa `OrderStateBase`, đăng ký trong `OrderStateFactory` và cập nhật enum `OrderStatus`.
- [ ] Mô tả trong `TransitionDescriptions` phải rõ ràng để đội CS đọc hiểu từ bảng `OrderTracking`.
- [ ] Bao bọc thao tác chuyển trạng thái trong transaction để tránh trạng thái bị cập nhật nhưng lịch sử không ghi.

## 🧪 Gợi ý kiểm thử
- Unit test từng state với `OrderStateContext` giả (dùng InMemory DbContext) để xác nhận `CanTransitionTo` và log mô tả đúng.
- Test trường hợp thất bại: cố chuyển từ `Completed` sang `Pending`, mong đợi `OrderStateResult.Success == false`.
- Test tích hợp toàn tuyến: chạy command `UpdateOrderStatusCommand` thông qua `CommandDispatcher`, đảm bảo `OrderTracking` có bản ghi mới.
