# 4 Design Patterns Khác Nên Tích Hợp Tiếp

## 📊 Tổng Quan

Dựa trên tính chất của dự án e-commerce (Moji Gift Store), dưới đây là **4 mẫu thiết kế** phù hợp nhất để tích hợp tiếp theo:

| # | Pattern | Loại | Ứng Dụng | Độ Ưu Tiên |
|---|---------|------|---------|-----------|
| 1 | **Factory Pattern** | Creational | Tạo các loại thanh toán | 🔴 Cao |
| 2 | **Strategy Pattern** | Behavioral | Xử lý chiến lược giảm giá | 🔴 Cao |
| 3 | **Observer Pattern** | Behavioral | Thông báo đơn hàng mới | 🟡 Trung |
| 4 | **Decorator Pattern** | Structural | Thêm tính năng phụ cho sản phẩm | 🟡 Trung |

---

## 1. Factory Pattern 🏭

### 🎯 Mục đích
**Tạo các loại thanh toán khác nhau mà không cần biết chi tiết từng loại**

### 📍 Áp dụng vào
Dự án hiện có **5 loại thanh toán** (COD, Bank Card, MoMo, ZaloPay, Internet Banking) được lưu trong database. Factory Pattern giúp:
- ✅ Tạo payment handler cho từng loại
- ✅ Xử lý logic thanh toán khác nhau (simulate, validate, encrypt)
- ✅ Mở rộng dễ dàng khi thêm phương thức thanh toán mới

### 📂 Files cần tạo

```
Services/
├── Interfaces/
│   └── IPaymentMethodFactory.cs     # Factory interface
│   └── IPaymentProcessor.cs         # Product interface
├── PaymentMethods/
│   ├── CodPaymentProcessor.cs       # Concrete product
│   ├── BankCardPaymentProcessor.cs  # Concrete product
│   ├── MomoPaymentProcessor.cs      # Concrete product
│   ├── ZaloPayPaymentProcessor.cs   # Concrete product
│   └── InternetBankingProcessor.cs  # Concrete product
└── PaymentMethodFactory.cs          # Concrete factory
```

### 💻 Ví dụ Code

```csharp
// Interface
public interface IPaymentProcessor
{
    Task<PaymentResult> ProcessAsync(Order order, PaymentData data);
    Task<bool> ValidateAsync(PaymentData data);
}

// Concrete Products
public class CodPaymentProcessor : IPaymentProcessor
{
    public async Task<PaymentResult> ProcessAsync(Order order, PaymentData data)
    {
        // Thanh toán tiền mặt khi nhận hàng
        return new PaymentResult { Success = true };
    }
}

public class MomoPaymentProcessor : IPaymentProcessor
{
    private readonly IPaymentService _paymentService;

    public async Task<PaymentResult> ProcessAsync(Order order, PaymentData data)
    {
        // Call Momo API
        var result = await _paymentService.CreateMomoTransaction(order.TotalAmount);
        return new PaymentResult { Success = result.IsSuccess };
    }
}

// Factory
public class PaymentMethodFactory : IPaymentMethodFactory
{
    public IPaymentProcessor CreatePaymentProcessor(PaymentType type)
    {
        return type switch
        {
            PaymentType.COD => new CodPaymentProcessor(),
            PaymentType.BankCard => new BankCardPaymentProcessor(),
            PaymentType.EWallet when /* Check if Momo */ => new MomoPaymentProcessor(),
            PaymentType.EWallet when /* Check if ZaloPay */ => new ZaloPayPaymentProcessor(),
            PaymentType.InternetBanking => new InternetBankingProcessor(),
            _ => throw new NotSupportedException()
        };
    }
}

// Usage
var factory = new PaymentMethodFactory();
var processor = factory.CreatePaymentProcessor(PaymentType.EWallet);
var result = await processor.ProcessAsync(order, paymentData);
```

### ✨ Lợi ích
- 🎁 Dễ thêm phương thức thanh toán mới
- 🔄 Không cần sửa HomeController
- 🧪 Dễ test từng loại thanh toán riêng lẻ

---

## 2. Strategy Pattern 📈

### 🎯 Mục đích
**Xử lý các chiến lược giảm giá khác nhau một cách linh hoạt**

### 📍 Áp dụng vào
Dự án hiện có bảng `DiscountCodes` với 2 loại giảm giá:
- **Percentage** (giảm %)
- **FixedAmount** (giảm số tiền cố định)

Strategy Pattern cho phép:
- ✅ Tính giảm giá theo từng chiến lược
- ✅ Thêm chiến lược mới (buy-one-get-one, combo, tiered discount, ...)
- ✅ Thay đổi chiến lược tại runtime

### 📂 Files cần tạo

```
Services/
├── Interfaces/
│   └── IDiscountStrategy.cs
│   └── IDiscountService.cs (cập nhật)
├── DiscountStrategies/
│   ├── PercentageDiscountStrategy.cs
│   ├── FixedAmountDiscountStrategy.cs
│   ├── BuyOneGetOneStrategy.cs         # Mới
│   ├── ComboDiscountStrategy.cs        # Mới
│   └── TieredDiscountStrategy.cs       # Mới
└── DiscountContext.cs
```

### 💻 Ví dụ Code

```csharp
// Strategy Interface
public interface IDiscountStrategy
{
    decimal CalculateDiscount(decimal cartTotal, DiscountCode code, List<CartItem> items);
    bool IsApplicable(DiscountCode code, decimal cartTotal);
}

// Concrete Strategies
public class PercentageDiscountStrategy : IDiscountStrategy
{
    public decimal CalculateDiscount(decimal cartTotal, DiscountCode code, List<CartItem> items)
    {
        if (cartTotal < (code.MinOrderValue ?? 0))
            return 0;

        var discount = cartTotal * (code.DiscountValue / 100);
        if (code.MaxDiscountAmount.HasValue)
            discount = Math.Min(discount, code.MaxDiscountAmount.Value);

        return discount;
    }

    public bool IsApplicable(DiscountCode code, decimal cartTotal)
        => code.DiscountType == DiscountType.Percentage
        && cartTotal >= (code.MinOrderValue ?? 0);
}

public class BuyOneGetOneStrategy : IDiscountStrategy
{
    public decimal CalculateDiscount(decimal cartTotal, DiscountCode code, List<CartItem> items)
    {
        // Tìm sản phẩm loại Y rẻ nhất
        // Nếu có sản phẩm X, giảm 50% cho sản phẩm Y
        var maxDiscount = items
            .Where(i => i.Category == code.TargetCategory)
            .OrderBy(i => i.Price)
            .FirstOrDefault()
            ?.Price * 0.5M ?? 0;

        return maxDiscount;
    }

    public bool IsApplicable(DiscountCode code, decimal cartTotal)
        => code.DiscountType == DiscountType.BuyOneGetOne;
}

// Context
public class DiscountContext
{
    private IDiscountStrategy _strategy;

    public DiscountContext(DiscountCode code)
    {
        _strategy = CreateStrategy(code.DiscountType);
    }

    private IDiscountStrategy CreateStrategy(DiscountType type) => type switch
    {
        DiscountType.Percentage => new PercentageDiscountStrategy(),
        DiscountType.FixedAmount => new FixedAmountDiscountStrategy(),
        DiscountType.BuyOneGetOne => new BuyOneGetOneStrategy(),
        DiscountType.Combo => new ComboDiscountStrategy(),
        DiscountType.Tiered => new TieredDiscountStrategy(),
        _ => throw new NotSupportedException()
    };

    public decimal CalculateDiscount(decimal cartTotal, DiscountCode code, List<CartItem> items)
        => _strategy.CalculateDiscount(cartTotal, code, items);
}

// Usage
var discount = new DiscountCode { DiscountType = DiscountType.BuyOneGetOne };
var context = new DiscountContext(discount);
var discountAmount = context.CalculateDiscount(cartTotal, discount, cartItems);
```

### ✨ Lợi ích
- 🎯 Tính toán giảm giá rõ ràng, dễ test
- 📦 Tách biệt logic từng chiến lược
- 🚀 Dễ thêm chiến lược mới mà không ảnh hưởng code hiện tại

---

## 3. Observer Pattern 👁️

### 🎯 Mục đích
**Đồng bộ mọi kênh thông báo (email, SMS, web push, logging, cập nhật kho) mỗi khi trạng thái đơn hàng thay đổi mà không làm controller thêm if/else.**

### 📍 Áp dụng vào
- 📥 Tạo đơn mới: thông báo cho khách, ghi log audit, thông báo nhân viên chăm sóc khách hàng
- 💳 Thanh toán thành công: gửi xác nhận, trừ tồn kho, kích hoạt marketing automation
- 🚚 Cập nhật giao hàng (Shipping/InTransit/Delivered): đẩy push notification và email tracking

### 🔧 Cấu trúc đề xuất

```
Services/
├── Interfaces/
│   ├── IOrderObserver.cs
│   └── IOrderEventPublisher.cs
├── Notifications/
│   ├── EmailNotificationObserver.cs
│   ├── SmsNotificationObserver.cs
│   ├── PushNotificationObserver.cs
│   ├── OrderLoggingObserver.cs
│   └── InventoryUpdateObserver.cs
└── OrderEventPublisher.cs
```

> Lưu ý: thư mục `Notifications/` có thể dùng lại các service sẵn có (`INotificationService`, `NotificationService`) để tránh lặp logic gửi.

### 💻 Ví dụ Code

```csharp
public interface IOrderObserver
{
    Task OnOrderPlacedAsync(Order order);
    Task OnOrderPaidAsync(Order order, PaymentResult payment);
    Task OnOrderShippedAsync(Order order);
}

public sealed class EmailNotificationObserver : IOrderObserver
{
    private readonly INotificationService _notification;

    public EmailNotificationObserver(INotificationService notification)
        => _notification = notification;

    public Task OnOrderPlacedAsync(Order order)
        => _notification.SendOrderUpdateNotificationAsync(order.UserId, order.OrderID, "Đã nhận đơn");

    public Task OnOrderPaidAsync(Order order, PaymentResult payment)
        => _notification.SendOrderUpdateNotificationAsync(order.UserId, order.OrderID, "Thanh toán thành công");

    public Task OnOrderShippedAsync(Order order)
        => _notification.SendOrderUpdateNotificationAsync(order.UserId, order.OrderID, "Đơn đang giao");
}

public sealed class InventoryUpdateObserver : IOrderObserver
{
    private readonly StoreDbContext _db;

    public InventoryUpdateObserver(StoreDbContext db) => _db = db;

    public async Task OnOrderPaidAsync(Order order, PaymentResult payment)
    {
        foreach (var detail in order.OrderDetails)
        {
            var product = await _db.Products.FindAsync(detail.ProductID);
            product.Stock -= detail.Quantity;
        }
        await _db.SaveChangesAsync();
    }

    public Task OnOrderPlacedAsync(Order order) => Task.CompletedTask;
    public Task OnOrderShippedAsync(Order order) => Task.CompletedTask;
}

public sealed class OrderEventPublisher : IOrderEventPublisher
{
    private readonly IEnumerable<IOrderObserver> _observers;

    public OrderEventPublisher(IEnumerable<IOrderObserver> observers)
        => _observers = observers;

    public Task PublishOrderPlacedAsync(Order order)
        => Task.WhenAll(_observers.Select(o => o.OnOrderPlacedAsync(order)));

    public Task PublishOrderPaidAsync(Order order, PaymentResult payment)
        => Task.WhenAll(_observers.Select(o => o.OnOrderPaidAsync(order, payment)));

    public Task PublishOrderShippedAsync(Order order)
        => Task.WhenAll(_observers.Select(o => o.OnOrderShippedAsync(order)));
}
```

### 🚀 Cách sử dụng trong dự án
1. **Đăng ký DI** trong `Program.cs` (hoặc extension) để tự động inject tất cả observers:
   ```csharp
   builder.Services.AddScoped<IOrderObserver, EmailNotificationObserver>();
   builder.Services.AddScoped<IOrderObserver, SmsNotificationObserver>();
   builder.Services.AddScoped<IOrderObserver, PushNotificationObserver>();
   builder.Services.AddScoped<IOrderObserver, InventoryUpdateObserver>();
   builder.Services.AddScoped<IOrderEventPublisher, OrderEventPublisher>();
   ```
2. **Inject `IOrderEventPublisher`** vào `OrderService`, `CheckoutController` hoặc `OrderStateService`:
   ```csharp
   public CheckoutController(IOrderEventPublisher publisher, ...)
   {
       _publisher = publisher;
   }
   ```
3. **Publish sự kiện** ngay sau khi hành động hoàn tất:
   ```csharp
   var order = await _orderService.CreateAsync(request);
   await _publisher.PublishOrderPlacedAsync(order);

   var payment = await _paymentService.ProcessAsync(order, payload);
   if (payment.Success)
   {
       await _publisher.PublishOrderPaidAsync(order, payment);
   }
   ```
4. **Bổ sung observer mới** (ví dụ gửi dữ liệu sang BI) chỉ cần tạo class mới và đăng ký DI, không sửa code cũ.

### ✨ Lợi ích
- 📌 Loose coupling giữa xử lý đơn và thông báo
- 🔌 Plug & play: thêm/bỏ kênh thông báo trong vài dòng đăng ký
- 🔁 Reuse service sẵn có (`NotificationService`, `INotificationService`)
- 🧪 Dễ test từng observer vì mỗi class có trách nhiệm duy nhất

---

## 4. Decorator Pattern 🎁

### 🎯 Mục đích
**Thêm tính năng bổ sung cho sản phẩm/đơn hàng một cách động**

### 📍 Áp dụng vào
Cho phép user thêm các option cho sản phẩm:
- 🎀 **GiftWrapping** (gói quà)
- ✍️ **Personalization** (viết tờ thiệp)
- 🚀 **ExpressShipping** (giao nhanh)
- 🔒 **Insurance** (bảo hiểm hàng)

Mỗi option thêm giá + logic xử lý riêng.

### 📂 Files cần tạo

```
Models/
├── Decorators/
│   ├── IProductDecorator.cs (hoặc IOrderDecorator.cs)
│   ├── GiftWrappingDecorator.cs
│   ├── PersonalizationDecorator.cs
│   ├── ExpressShippingDecorator.cs
│   └── InsuranceDecorator.cs
```

### 💻 Ví dụ Code

```csharp
// Component Interface
public interface IOrderDecorator
{
    decimal GetTotalPrice();
    List<string> GetFeatures();
    string GetDescription();
}

// Concrete Component
public class BaseOrder : IOrderDecorator
{
    protected Order Order { get; set; }

    public BaseOrder(Order order)
    {
        Order = order;
    }

    public virtual decimal GetTotalPrice()
        => Order.TotalAmount;

    public virtual List<string> GetFeatures()
        => new List<string> { "Order" };

    public virtual string GetDescription()
        => $"Đơn hàng #{Order.OrderID}";
}

// Decorators
public class GiftWrappingDecorator : IOrderDecorator
{
    private readonly IOrderDecorator _order;
    private const decimal GiftWrappingPrice = 25000; // 25k

    public GiftWrappingDecorator(IOrderDecorator order)
    {
        _order = order;
    }

    public decimal GetTotalPrice()
        => _order.GetTotalPrice() + GiftWrappingPrice;

    public List<string> GetFeatures()
    {
        var features = _order.GetFeatures();
        features.Add("🎀 Gói quà đặc biệt (+25,000₫)");
        return features;
    }

    public string GetDescription()
        => _order.GetDescription() + " + Gói quà";
}

public class PersonalizationDecorator : IOrderDecorator
{
    private readonly IOrderDecorator _order;
    private const decimal PersonalizationPrice = 15000; // 15k
    public string Message { get; set; }

    public PersonalizationDecorator(IOrderDecorator order, string message = "")
    {
        _order = order;
        Message = message;
    }

    public decimal GetTotalPrice()
        => _order.GetTotalPrice() + PersonalizationPrice;

    public List<string> GetFeatures()
    {
        var features = _order.GetFeatures();
        features.Add($"✍️ Viết tờ thiệp: \"{Message}\" (+15,000₫)");
        return features;
    }

    public string GetDescription()
        => _order.GetDescription() + " + Thiệp chúc mừng";
}

public class ExpressShippingDecorator : IOrderDecorator
{
    private readonly IOrderDecorator _order;
    private const decimal ExpressShippingPrice = 50000; // 50k

    public ExpressShippingDecorator(IOrderDecorator order)
    {
        _order = order;
    }

    public decimal GetTotalPrice()
        => _order.GetTotalPrice() + ExpressShippingPrice;

    public List<string> GetFeatures()
    {
        var features = _order.GetFeatures();
        features.Add("🚀 Giao hàng hỏa tốc trong ngày (+50,000₫)");
        return features;
    }

    public string GetDescription()
        => _order.GetDescription() + " + Giao nhanh";
}

public class InsuranceDecorator : IOrderDecorator
{
    private readonly IOrderDecorator _order;
    private readonly decimal _insuranceRate = 0.02m; // 2% giá trị đơn hàng

    public InsuranceDecorator(IOrderDecorator order)
    {
        _order = order;
    }

    public decimal GetTotalPrice()
        => _order.GetTotalPrice() + (_order.GetTotalPrice() * _insuranceRate);

    public List<string> GetFeatures()
    {
        var features = _order.GetFeatures();
        var insurancePrice = _order.GetTotalPrice() * _insuranceRate;
        features.Add($"🔒 Bảo hiểm hàng hóa 2% (+{insurancePrice:N0}₫)");
        return features;
    }

    public string GetDescription()
        => _order.GetDescription() + " + Bảo hiểm";
}

// Usage
var baseOrder = new BaseOrder(order);

// Thêm tính năng từng cái một
IOrderDecorator decoratedOrder = baseOrder;

if (user.WantGiftWrapping)
    decoratedOrder = new GiftWrappingDecorator(decoratedOrder);

if (user.WantPersonalization)
    decoratedOrder = new PersonalizationDecorator(decoratedOrder, "Happy Birthday!");

if (user.WantExpressShipping)
    decoratedOrder = new ExpressShippingDecorator(decoratedOrder);

if (user.WantInsurance)
    decoratedOrder = new InsuranceDecorator(decoratedOrder);

// Kết quả cuối cùng
decimal finalPrice = decoratedOrder.GetTotalPrice(); // Tổng giá
var features = decoratedOrder.GetFeatures();         // Danh sách tính năng
var description = decoratedOrder.GetDescription();   // Mô tả

// Hiển thị
ViewBag.Features = features;
ViewBag.FinalPrice = finalPrice;
```

### ✨ Lợi ích
- 🎯 Động: Thêm tính năng lúc runtime
- 🔄 Linh hoạt: Kết hợp các option tùy ý
- 🧩 Modular: Mỗi decorator độc lập
- 🧪 Testable: Dễ test từng decorator riêng

---

## 📋 Bảng So Sánh

| Pattern | Mục đích | Phức tạp | Lợi ích | Rủi ro |
|---------|---------|---------|---------|---------|
| **Factory** | Tạo objects khác nhau | Trung bình | Tách tạo objects, dễ mở rộng | Có thể over-engineer |
| **Strategy** | Thay đổi hành vi | Thấp | Rõ ràng, dễ test, linh hoạt | Multiple classes |
| **Observer** | Hoặc động tính năng | Cao | Loosely coupled, event-driven | Khó debug, complex flow |
| **Decorator** | Thêm tính năng động | Trung bình | Flexible, composable | Wrapper overhead |

---

## 🚀 Lộ Trình Tích Hợp

### Phase 1: Factory Pattern (1-2 tuần)
- Tách payment processors
- Tạo payment factory
- Test với 5 loại thanh toán

### Phase 2: Strategy Pattern (1 tuần)
- Refactor discount calculation
- Thêm new discount types
- Update admin management interface

### Phase 3: Observer Pattern (1-2 tuần)
- Setup event publisher
- Implement all observers
- Integration test

### Phase 4: Decorator Pattern (1 tuần)
- Add order options
- Update checkout flow
- Update order display

---

## 📚 Tham khảo Thêm

- **Refactoring Guru**: https://refactoring.guru/design-patterns
- **Microsoft Docs**: Pattern Implementation
- **GOF Design Patterns Book**: Kinh thánh design patterns

---

## ❓ Câu hỏi & Lựa chọn

**Q: Nên tích hợp theo thứ tự nào?**
A: Factory → Strategy → Observer → Decorator

**Q: Có thể tích hợp cùng lúc không?**
A: Có, nhưng nên làm từng cái để tránh rối. Factory độc lập nhất.

**Q: Có pattern nào khác tốt hơn?**
A: Có thể thêm:
- **Command Pattern** cho order management
- **State Pattern** cho order workflow
- **Repository Pattern** (đã có) cho data access

---

Bạn muốn tôi bắt đầu tích hợp pattern nào trước? 🚀
