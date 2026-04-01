# Hướng dẫn Factory Pattern

## 🎯 Mục tiêu
Chuẩn hoá việc khởi tạo các bộ xử lý thanh toán (`IPaymentProcessor`) để controller/checkout chỉ cần truyền `PaymentType` và không phải biết lớp cụ thể hoặc phụ thuộc đi kèm.

## 📁 Cấu trúc thư mục & mã nguồn
| Đường dẫn | Vai trò |
|-----------|---------|
| Services/Interfaces/IPaymentProcessor.cs | Giao diện khai báo `PaymentType SupportedPaymentType { get; }` và `Task<PaymentResult> ProcessAsync(PaymentRequest request)`. |
| Services/PaymentProcessors/*.cs | Các chiến lược thanh toán: COD, BankCard, EWallet, InternetBanking, QRCode. Mỗi lớp inject SDK riêng. |
| Services/PaymentProcessors/PaymentProcessorFactory.cs | Factory trung tâm, ánh xạ `PaymentType` -> processor bằng DI. |
| Services/PaymentService.cs | Dịch vụ nghiệp vụ, gọi factory và cập nhật `Order`/`PaymentLogs`. |
| Models/PaymentResult.cs, PaymentRequest.cs | DTO tiêu chuẩn cho đầu vào/đầu ra. |

## ⚙️ Quy trình thực thi
1. Controller nhận yêu cầu thanh toán, map `PaymentMethodId` sang enum `PaymentType`.
2. `PaymentService.ProcessAsync` gọi `PaymentProcessorFactory.CreateProcessor(paymentType)`.
3. Factory dùng `IServiceProvider.GetRequiredService<T>()` để lấy processor tương ứng (đã đăng ký trong DI).
4. Processor thực thi `ProcessAsync`: chuẩn bị payload, gọi gateway, chuyển đổi phản hồi sang `PaymentResult`.
5. `PaymentService` ghi nhận kết quả, cập nhật trạng thái đơn và bắn thông báo nếu thành công/thất bại.

## 🧩 Ví dụ mã
```csharp
// Services/Interfaces/IPaymentProcessor.cs
public interface IPaymentProcessor
{
    PaymentType SupportedPaymentType { get; }
    Task<PaymentResult> ProcessAsync(PaymentRequest request, CancellationToken cancellationToken = default);
}
```

```csharp
// Services/PaymentProcessors/PaymentProcessorFactory.cs
public sealed class PaymentProcessorFactory
{
    private readonly IServiceProvider _serviceProvider;
    public PaymentProcessorFactory(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public IPaymentProcessor CreateProcessor(PaymentType paymentType) => paymentType switch
    {
        PaymentType.CashOnDelivery => _serviceProvider.GetRequiredService<CodPaymentProcessor>(),
        PaymentType.BankCard => _serviceProvider.GetRequiredService<BankCardPaymentProcessor>(),
        PaymentType.EWallet => _serviceProvider.GetRequiredService<EWalletPaymentProcessor>(),
        PaymentType.InternetBanking => _serviceProvider.GetRequiredService<InternetBankingPaymentProcessor>(),
        PaymentType.QRCode => _serviceProvider.GetRequiredService<QRCodePaymentProcessor>(),
        _ => throw new NotSupportedException($"Payment type {paymentType} is not supported")
    };
}
```

```csharp
// Services/PaymentService.cs (rút gọn)
public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
{
    var processor = _processorFactory.CreateProcessor(request.PaymentType);
    var result = await processor.ProcessAsync(request);

    await _orderRepository.UpdatePaymentAsync(request.OrderId, result);
    await _notificationService.NotifyPaymentAsync(request.OrderId, result);
    return result;
}
```

## ✅ Checklist triển khai
- [ ] Đăng ký tất cả processor và factory trong `Program.cs` bằng `AddScoped`.
- [ ] Processor không nên truy cập `HttpContext`; truyền dữ liệu cần thiết qua `PaymentRequest` để dễ test.
- [ ] `PaymentResult` phải chứa mã giao dịch từ gateway để thuận tiện tra soát.
- [ ] Ghi log toàn bộ payload gửi/nhận (ẩn thông tin nhạy cảm) để phục vụ hỗ trợ khách hàng.

## 🚀 Mở rộng
1. Thêm enum mới vào `PaymentType` và cập nhật map trong factory.
2. Tạo lớp processor mới, inject cấu hình qua `IOptions<PaymentGatewayOptions>`.
3. Cập nhật UI quản trị để bật/tắt loại thanh toán bằng cách cấu hình dữ liệu thay vì sửa code.

## 🧪 Gợi ý kiểm thử
- Unit test factory: giả lập `IServiceProvider` với `ServiceCollection`, đảm bảo mỗi enum trả về đúng kiểu.
- Unit test từng processor bằng cách mock HTTP client hoặc SDK để mô phỏng cả trường hợp thành công và thất bại.
- Test tích hợp PaymentService: dùng `InMemoryDatabase` cho EF, đảm bảo trạng thái đơn đổi đúng với từng `PaymentResult`.
