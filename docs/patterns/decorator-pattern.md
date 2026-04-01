# Hướng dẫn Decorator Pattern

## 🎯 Mục tiêu
Cho phép gắn các dịch vụ cộng thêm (gói quà, khắc chữ, giao nhanh, bảo hiểm…) vào đơn hàng ngay lúc runtime mà không cần tạo hàng loạt lớp dẫn xuất mới. Mỗi decorator chỉ tập trung bổ sung giá tiền và mô tả cho một tính năng.

## 📁 Cấu trúc thư mục & mã nguồn
| Đường dẫn | Vai trò |
|-----------|---------|
| Models/Order.cs | Thực thể gốc chứa thông tin đơn và tổng tiền ban đầu. |
| Models/Decorators/IOrderDecorator.cs *(tạo mới)* | Hợp đồng chung mô tả các phép tính như `GetTotalPrice()` và `GetFeatures()`. |
| Models/Decorators/BaseOrderDecorator.cs *(tạo mới)* | Đóng vai trò lớp bao bọc mặc định, chuyển tiếp sang `Order`. |
| Models/Decorators/GiftWrappingDecorator.cs, PersonalizationDecorator.cs… | Các decorator cụ thể, mỗi lớp cộng thêm giá trị và ghi log lý do tăng giá. |
| Services/Checkout/CheckoutService.cs | Nơi kết hợp các decorator dựa trên lựa chọn của khách hàng trước khi lưu đơn. |

## ⚙️ Quy trình thực thi
1. Bắt đầu bằng `IOrderDecorator current = new BaseOrderDecorator(order);`.
2. Với mỗi tuỳ chọn khách bật, khởi tạo decorator tương ứng và truyền `current` vào constructor để xâu chuỗi: `current = new GiftWrappingDecorator(current, request.WrapMessage);`.
3. Sau khi xâu chuỗi xong, gọi `current.GetTotalPrice()` để lấy tổng tiền mới và `current.GetFeatures()` để render lý do trong giao diện và email.
4. Lưu danh sách tuỳ chọn (có thể serialize từ `GetFeatures()`) sang bảng OrderDetails để khi hiển thị lại có thể tái tạo pipeline decorator.

## 🧩 Ví dụ mã
```csharp
// Models/Decorators/IOrderDecorator.cs
public interface IOrderDecorator
{
    decimal GetTotalPrice();
    IReadOnlyList<string> GetFeatures();
}

public sealed class BaseOrderDecorator : IOrderDecorator
{
    private readonly Order _order;
    public BaseOrderDecorator(Order order) => _order = order;

    public decimal GetTotalPrice() => _order.TotalPrice;
    public IReadOnlyList<string> GetFeatures() => new[] { $"Tổng gốc: {_order.TotalPrice:n0} VND" };
}
```

```csharp
// Models/Decorators/GiftWrappingDecorator.cs
public sealed class GiftWrappingDecorator : IOrderDecorator
{
    private readonly IOrderDecorator _inner;
    private readonly string _message;
    private const decimal GiftWrappingFee = 25000m;

    public GiftWrappingDecorator(IOrderDecorator inner, string message)
    {
        _inner = inner;
        _message = message;
    }

    public decimal GetTotalPrice() => _inner.GetTotalPrice() + GiftWrappingFee;

    public IReadOnlyList<string> GetFeatures()
        => _inner.GetFeatures().Append($"Gói quà +{GiftWrappingFee:n0} VND ({_message})").ToList();
}
```

```csharp
// Services/Checkout/CheckoutService.cs (rút gọn)
public async Task<CheckoutSummary> BuildOrderSummaryAsync(CheckoutRequest request)
{
    var order = await _orderFactory.CreateDraftAsync(request);
    IOrderDecorator decorated = new BaseOrderDecorator(order);

    if (request.EnableGiftWrap)
        decorated = new GiftWrappingDecorator(decorated, request.WrapMessage);
    if (request.EnableExpress)
        decorated = new ExpressShippingDecorator(decorated, request.TargetDate);
    if (request.EnableInsurance)
        decorated = new InsuranceDecorator(decorated);

    order.TotalPrice = decorated.GetTotalPrice();
    order.AddOns = decorated.GetFeatures();
    return new CheckoutSummary(order, decorated.GetFeatures());
}
```

## ✅ Checklist triển khai
- [ ] Các decorator phải bất biến, nhận dữ liệu cấu hình qua constructor.
- [ ] Không truy cập trực tiếp `Order` trong controller; luôn thao tác qua `IOrderDecorator` để đảm bảo cùng pipeline cho email và PDF.
- [ ] Sắp xếp thứ tự decorator theo quy tắc tính phí (ví dụ bảo hiểm dựa trên tổng cuối nên áp dụng sau cùng).
- [ ] Lưu dấu vết `GetFeatures()` để CS có thể giải thích cho khách tại sao tổng tiền thay đổi.

## 🧪 Gợi ý kiểm thử
- Dùng một fake decorator trả về giá cố định để unit test từng decorator con: đảm bảo phí cộng thêm và mô tả chính xác.
- Test tích hợp quy trình checkout: gửi request bật nhiều tuỳ chọn, xác nhận tổng tiền cuối và dữ liệu lưu trong OrderDetails khớp `GetFeatures()`.
