# Hướng dẫn Strategy Pattern

## 🎯 Mục tiêu
Cô lập từng thuật toán giảm giá (phần trăm, số tiền cố định, combo, mua 1 tặng 1, bậc thang theo giá trị giỏ hàng…) thành các strategy riêng để dễ mở rộng và kiểm thử.

## 📁 Cấu trúc thư mục & mã nguồn
| Đường dẫn | Vai trò |
|-----------|---------|
| Models/DiscountCode.cs | Lưu metadata chương trình: `DiscountType`, `Value`, `MaxDiscount`, `MinOrderValue`, `StartDate`, `EndDate`. |
| Services/Interfaces/IDiscountStrategy.cs *(tạo mới)* | Hợp đồng gồm `IsApplicable` và `CalculateDiscount`. |
| Services/DiscountStrategies/*.cs | Các strategy cụ thể: Percentage, FixedAmount, BuyOneGetOne, Combo, Tiered. |
| Services/DiscountStrategies/DiscountContext.cs | Bộ chọn strategy dựa trên `DiscountType`. |
| Services/Cart/DiscountService.cs | Nơi controller gọi để áp dụng voucher lên giỏ hàng. |

## ⚙️ Quy trình thực thi
1. Controller gửi `ApplyDiscountRequest` chứa `discountCode`, giỏ hàng hiện tại.
2. `DiscountService` tải `DiscountCode` từ DB, kiểm tra ngày hiệu lực.
3. `DiscountContext.Resolve(code.DiscountType)` lấy strategy phù hợp và gọi `IsApplicable` (kiểm tra min order, sản phẩm áp dụng, giới hạn số lần).
4. Nếu hợp lệ, gọi `CalculateDiscount` để nhận số tiền giảm và áp dụng cho tổng đơn, đồng thời lưu lý do hiển thị cho người dùng.

## 🧩 Ví dụ mã
```csharp
// Services/Interfaces/IDiscountStrategy.cs
public interface IDiscountStrategy
{
    DiscountType DiscountType { get; }
    bool IsApplicable(DiscountCode code, CartSnapshot cart);
    decimal CalculateDiscount(DiscountCode code, CartSnapshot cart);
}
```

```csharp
// Services/DiscountStrategies/PercentageDiscountStrategy.cs
public sealed class PercentageDiscountStrategy : IDiscountStrategy
{
    public DiscountType DiscountType => DiscountType.Percentage;

    public bool IsApplicable(DiscountCode code, CartSnapshot cart)
        => cart.Total >= code.MinOrderValue && code.StartDate <= DateTime.UtcNow && code.EndDate >= DateTime.UtcNow;

    public decimal CalculateDiscount(DiscountCode code, CartSnapshot cart)
    {
        var discount = cart.Total * (code.Value / 100m);
        return Math.Min(discount, code.MaxDiscount ?? discount);
    }
}
```

```csharp
// Services/DiscountStrategies/DiscountContext.cs
public sealed class DiscountContext
{
    private readonly IReadOnlyDictionary<DiscountType, IDiscountStrategy> _strategies;

    public DiscountContext(IEnumerable<IDiscountStrategy> strategies)
        => _strategies = strategies.ToDictionary(x => x.DiscountType);

    public IDiscountStrategy Resolve(DiscountType discountType)
        => _strategies.TryGetValue(discountType, out var strategy)
            ? strategy
            : throw new InvalidOperationException($"Discount type {discountType} chưa được hỗ trợ");
}
```

```csharp
// Services/Cart/DiscountService.cs (rút gọn)
public async Task<DiscountResult> ApplyAsync(string code, CartSnapshot cart)
{
    var discountCode = await _discountRepository.FindActiveAsync(code)
        ?? throw new BusinessException("Mã giảm giá không tồn tại hoặc đã hết hạn");

    var strategy = _discountContext.Resolve(discountCode.DiscountType);
    if (!strategy.IsApplicable(discountCode, cart))
        return DiscountResult.Fail("Không đáp ứng điều kiện tối thiểu");

    var amount = strategy.CalculateDiscount(discountCode, cart);
    return DiscountResult.Ok(amount, strategy.GetType().Name);
}
```

## ✅ Checklist triển khai
- [ ] Strategy không được truy cập `HttpContext`; dùng `CartSnapshot` (bao gồm tổng tiền, danh sách `CartItem`) để tính toán.
- [ ] Ghi log chiến lược đã dùng để đội marketing biết chương trình nào hiệu quả.
- [ ] Trả về thông điệp rõ ràng cho người dùng nếu `IsApplicable` thất bại.
- [ ] Lưu `DiscountType` ở dạng enum trong DB để mapping dễ dàng.

## 🧪 Gợi ý kiểm thử
- Unit test từng strategy với nhiều bộ dữ liệu, đặc biệt các ngưỡng giới hạn (max discount, min order).
- Test DiscountContext để chắc chắn việc đăng ký thiếu strategy sẽ ném exception sớm.
- Integration test DiscountService với giỏ hàng thật để đảm bảo tổng tiền sau giảm khớp UI.
