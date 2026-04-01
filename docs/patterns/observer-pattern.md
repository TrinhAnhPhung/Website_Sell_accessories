# Hướng dẫn Observer Pattern

## 🎯 Mục tiêu
Tách việc phát sinh sự kiện đơn hàng khỏi các kênh phản ứng (email, SMS, push, cập nhật tồn kho…) để có thể bổ sung/bỏ bớt kênh mà không chạm vào controller hay service lõi.

## 📁 Cấu trúc thư mục & mã nguồn
| Đường dẫn | Vai trò |
|-----------|---------|
| Services/Interfaces/IOrderObserver.cs *(tạo mới)* | Khai báo các hook `OnOrderPlacedAsync`, `OnOrderPaidAsync`, `OnOrderShippedAsync`. |
| Services/Interfaces/IOrderEventPublisher.cs *(tạo mới)* | Interface cho publisher trung tâm, nhận domain event và gọi các observer. |
| Services/Notifications/*.cs | Các observer cụ thể: EmailNotificationObserver, SmsNotificationObserver, PushNotificationObserver, InventorySyncObserver… |
| Services/Orders/OrderEventPublisher.cs | Lớp hiện thực publisher, inject `IEnumerable<IOrderObserver>` và chạy tuần tự/ song song. |
| Services/NotificationService.cs, Models/PushNotification.cs | Tái sử dụng làm helper gửi thông báo thật.

## ⚙️ Quy trình thực thi
1. Các service như `CheckoutService`, `PaymentService`, `OrderStateService` chỉ gọi `await _publisher.PublishOrderPaidAsync(order, paymentResult);` ngay sau khi giao dịch commit.
2. `OrderEventPublisher` nhập danh sách observer qua DI, log thời gian và gọi lần lượt từng observer để tránh thất thoát log.
3. Mỗi observer ánh xạ sự kiện sang hành vi riêng: gửi email, gửi SMS, ghi log, cập nhật tồn kho, đẩy notification vào bảng `PushNotification`.
4. Nếu một observer lỗi, publisher có thể retry hoặc tiếp tục với observer còn lại và gom lỗi trả về cho caller.

## 🧩 Ví dụ mã
```csharp
// Services/Interfaces/IOrderObserver.cs
public interface IOrderObserver
{
    Task OnOrderPlacedAsync(Order order, CancellationToken token);
    Task OnOrderPaidAsync(Order order, PaymentResult payment, CancellationToken token);
    Task OnOrderShippedAsync(Order order, CancellationToken token);
}
```

```csharp
// Services/Orders/OrderEventPublisher.cs
public sealed class OrderEventPublisher : IOrderEventPublisher
{
    private readonly IReadOnlyList<IOrderObserver> _observers;
    private readonly ILogger<OrderEventPublisher> _logger;

    public OrderEventPublisher(IEnumerable<IOrderObserver> observers, ILogger<OrderEventPublisher> logger)
    {
        _observers = observers.ToList();
        _logger = logger;
    }

    public async Task PublishOrderPaidAsync(Order order, PaymentResult payment, CancellationToken token = default)
        => await BroadcastAsync(observer => observer.OnOrderPaidAsync(order, payment, token));

    private async Task BroadcastAsync(Func<IOrderObserver, Task> invoke)
    {
        foreach (var observer in _observers)
        {
            try
            {
                await invoke(observer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Order observer {Observer} failed", observer.GetType().Name);
            }
        }
    }
}
```

```csharp
// Services/Notifications/EmailNotificationObserver.cs
public sealed class EmailNotificationObserver : IOrderObserver
{
    private readonly INotificationService _notificationService;

    public EmailNotificationObserver(INotificationService notificationService)
        => _notificationService = notificationService;

    public Task OnOrderPlacedAsync(Order order, CancellationToken token)
        => _notificationService.SendOrderPlacedEmailAsync(order);

    public Task OnOrderPaidAsync(Order order, PaymentResult payment, CancellationToken token)
        => _notificationService.SendPaymentSuccessEmailAsync(order, payment);

    public Task OnOrderShippedAsync(Order order, CancellationToken token)
        => _notificationService.SendShipmentEmailAsync(order);
}
```

## ✅ Checklist triển khai
- [ ] Đăng ký tất cả observer trong DI: `builder.Services.AddScoped<IOrderObserver, EmailNotificationObserver>();` …
- [ ] Observer phải idempotent để publisher có thể retry khi gặp lỗi tạm thời.
- [ ] Nếu cần chạy song song, dùng `Task.WhenAll` nhưng nhớ giới hạn số lượng để không làm nghẽn SMTP/SMS.
- [ ] Sự kiện phải được phát sau khi transaction EF hoàn thành nhằm tránh thông báo sai dữ liệu.

## 🧪 Gợi ý kiểm thử
- Unit test publisher bằng cách cung cấp 2 observer giả, đảm bảo cả hai đều được gọi và lỗi bị log lại.
- Unit test từng observer với mock `INotificationService`/`IInventoryService` để xác nhận payload chuẩn.
- Test tích hợp: triển khai observer gửi notification thực, chạy end-to-end khi đặt đơn mới để đảm bảo các kênh đều nhận sự kiện.
