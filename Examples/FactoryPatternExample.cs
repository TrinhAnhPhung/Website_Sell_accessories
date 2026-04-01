/*
 * ===================================================================
 * FACTORY PATTERN EXAMPLE - PAYMENT PROCESSING
 * ===================================================================
 *
 * File này minh họa chi tiết cách Factory Pattern hoạt động
 * trong hệ thống thanh toán của dự án.
 *
 * Để chạy ví dụ này, bạn có thể:
 * 1. Copy code vào LINQPad hoặc Test project
 * 2. Hoặc đọc comments để hiểu luồng xử lý
 */

using SportsStore.Models;
using SportsStore.Services;
using SportsStore.Services.Interfaces;
using SportsStore.Services.PaymentProcessors;

namespace SportsStore.Examples
{
    /// <summary>
    /// Ví dụ minh họa Factory Pattern cho thanh toán
    /// </summary>
    public class FactoryPatternExample
    {
        /*
        ====================================================================
        SCENARIO 1: Thanh toán COD (Thanh toán khi nhận hàng)
        ====================================================================
        */
        public static async Task Example1_CODPayment()
        {
            Console.WriteLine("\n" + new string('=', 70));
            Console.WriteLine("SCENARIO 1: Thanh toán COD (Cash on Delivery)");
            Console.WriteLine(new string('=', 70));

            // Step 1: Tạo Payment Request (từ phía user)
            var paymentRequest = new PaymentRequest
            {
                OrderId = 101,
                PaymentMethodId = 1,  // COD method ID
                Amount = 500000,
                Currency = "VND",
                UserId = 5
            };
            Console.WriteLine("📋 Step 1: Tạo Payment Request");
            Console.WriteLine($"   - OrderId: {paymentRequest.OrderId}");
            Console.WriteLine($"   - Amount: {paymentRequest.Amount:N0} VND");
            Console.WriteLine($"   - PaymentType: COD");

            // Step 2: Factory tạo CodPaymentProcessor
            var factory = new PaymentProcessorFactory(null); // Mock
            Console.WriteLine("\n🏭 Step 2: Factory.CreateProcessor(PaymentType.COD)");
            Console.WriteLine("   ↓");
            Console.WriteLine("   Factory.CreateProcessor() nhận PaymentType.COD");
            Console.WriteLine("   ↓");
            Console.WriteLine("   return new CodPaymentProcessor()");
            var codProcessor = new CodPaymentProcessor();
            Console.WriteLine($"   ✅ Kết quả: {codProcessor.GetType().Name}");

            // Step 3: Processor xử lý thanh toán
            Console.WriteLine("\n⚙️  Step 3: CodPaymentProcessor.ProcessAsync(request)");
            var result = await codProcessor.ProcessAsync(paymentRequest);
            Console.WriteLine("   - Không cần xác thực (COD không cần trước)");
            Console.WriteLine("   - Tạo Transaction ID: " + result.TransactionId);
            Console.WriteLine("   - PaymentStatus: " + result.PaymentStatus);

            // Step 4: Kết quả
            Console.WriteLine("\n✅ Step 4: Kết Quả");
            Console.WriteLine($"   - Success: {result.Success}");
            Console.WriteLine($"   - Message: {result.Message}");
            Console.WriteLine($"   - TransactionId: {result.TransactionId}");
        }

        /*
        ====================================================================
        SCENARIO 2: Thanh toán thẻ ngân hàng (Bank Card)
        ====================================================================
        */
        public static async Task Example2_BankCardPayment()
        {
            Console.WriteLine("\n" + new string('=', 70));
            Console.WriteLine("SCENARIO 2: Thanh toán Thẻ Ngân Hàng");
            Console.WriteLine(new string('=', 70));

            // Step 1: User nhập thông tin thẻ
            var paymentRequest = new PaymentRequest
            {
                OrderId = 102,
                PaymentMethodId = 2,  // BankCard method ID
                Amount = 1500000,
                Currency = "VND",
                CardNumber = "4111111111111111",
                CardholderName = "Nguyen Van A",
                ExpiryMonth = "12",
                ExpiryYear = "2025",
                CVV = "123",
                UserId = 5
            };
            Console.WriteLine("💳 Step 1: User nhập thông tin thẻ");
            Console.WriteLine($"   - CardNumber: {paymentRequest.CardNumber}");
            Console.WriteLine($"   - CardholderName: {paymentRequest.CardholderName}");
            Console.WriteLine($"   - Amount: {paymentRequest.Amount:N0} VND");

            // Step 2: Factory tạo BankCardPaymentProcessor
            Console.WriteLine("\n🏭 Step 2: Factory.CreateProcessor(PaymentType.BankCard)");
            Console.WriteLine("   ↓");
            Console.WriteLine("   return new BankCardPaymentProcessor()");
            var cardProcessor = new BankCardPaymentProcessor();
            Console.WriteLine($"   ✅ Kết quả: {cardProcessor.GetType().Name}");

            // Step 3: Processor xử lý (Validate + Mô phỏng)
            Console.WriteLine("\n⚙️  Step 3: BankCardPaymentProcessor.ProcessAsync(request)");
            Console.WriteLine("   1️⃣  Validate card number (length >= 16)");
            var result = await cardProcessor.ProcessAsync(paymentRequest);
            Console.WriteLine($"   2️⃣  Mô phỏng giao dịch (90% success rate)");
            Console.WriteLine($"   3️⃣  Kết quả: {(result.Success ? "✅ THÀNH CÔNG" : "❌ THẤT BẠI")}");

            // Step 4: Kết quả
            Console.WriteLine("\n✅ Step 4: Kết Quả");
            Console.WriteLine($"   - Success: {result.Success}");
            Console.WriteLine($"   - Message: {result.Message}");
            Console.WriteLine($"   - TransactionId: {result.TransactionId}");
            Console.WriteLine($"   - PaymentStatus: {result.PaymentStatus}");
        }

        /*
        ====================================================================
        SCENARIO 3: Thanh toán Ví Điện Tử (EWallet - MoMo/ZaloPay)
        ====================================================================
        */
        public static async Task Example3_EWalletPayment()
        {
            Console.WriteLine("\n" + new string('=', 70));
            Console.WriteLine("SCENARIO 3: Thanh toán Ví Điện Tử (MoMo/ZaloPay)");
            Console.WriteLine(new string('=', 70));

            // Step 1: User chọn ví điện tử
            var paymentRequest = new PaymentRequest
            {
                OrderId = 103,
                PaymentMethodId = 3,  // EWallet method ID
                Amount = 2500000,
                Currency = "VND",
                ReturnUrl = "https://mojigift.com/checkout/success",
                UserId = 5
            };
            Console.WriteLine("💰 Step 1: User chọn EWallet thanh toán");
            Console.WriteLine($"   - OrderId: {paymentRequest.OrderId}");
            Console.WriteLine($"   - Amount: {paymentRequest.Amount:N0} VND");
            Console.WriteLine($"   - PaymentMethod: EWallet (MoMo/ZaloPay)");

            // Step 2: Factory tạo EWalletPaymentProcessor
            Console.WriteLine("\n🏭 Step 2: Factory.CreateProcessor(PaymentType.EWallet)");
            Console.WriteLine("   ↓");
            Console.WriteLine("   return new EWalletPaymentProcessor()");
            var ewalletProcessor = new EWalletPaymentProcessor();
            Console.WriteLine($"   ✅ Kết quả: {ewalletProcessor.GetType().Name}");

            // Step 3: Processor tạo Redirect URL
            Console.WriteLine("\n⚙️  Step 3: EWalletPaymentProcessor.ProcessAsync(request)");
            var result = await ewalletProcessor.ProcessAsync(paymentRequest);
            Console.WriteLine("   1️⃣  Tạo TransactionId: " + result.TransactionId);
            Console.WriteLine("   2️⃣  Tạo RedirectUrl: " + result.RedirectUrl);
            Console.WriteLine("   3️⃣  Trả về trang redirect");

            // Step 4: Kết quả + Next Steps
            Console.WriteLine("\n✅ Step 4: Kết Quả");
            Console.WriteLine($"   - Success: {result.Success}");
            Console.WriteLine($"   - Message: {result.Message}");
            Console.WriteLine($"   - TransactionId: {result.TransactionId}");
            Console.WriteLine($"   - PaymentStatus: {result.PaymentStatus}");
            Console.WriteLine($"\n📲 Step 5: Redirect user đến:");
            Console.WriteLine($"   {result.RedirectUrl}");
            Console.WriteLine("\n💡 User quét mã, thanh toán qua MoMo/ZaloPay → Callback → Cập nhật order");
        }

        /*
        ====================================================================
        SCENARIO 4: So Sánh Cách Cũ (Switch) vs Cách Mới (Factory)
        ====================================================================
        */
        public static class ComparisonOldVsNew
        {
            // ❌ CÁCH CŨ: Monolithic PaymentService với Switch Statement
            public static async Task<PaymentResult> OldWay_DirectSwitch(PaymentRequest request, PaymentType paymentType)
            {
                Console.WriteLine("\n" + new string('=', 70));
                Console.WriteLine("❌ CÁCH CŨ: Switch Statement (Hard to Maintain)");
                Console.WriteLine(new string('=', 70));

                // ALL LOGIC TRONG 1 METHOD - Khó bảo trì!
                switch (paymentType)
                {
                    case PaymentType.COD:
                        Console.WriteLine("\n[PaymentService.ProcessPaymentAsync]");
                        Console.WriteLine("  switch (paymentType)");
                        Console.WriteLine("    case PaymentType.COD:");
                        Console.WriteLine("      return ProcessCODPayment() ← Method 1");
                        return new PaymentResult
                        {
                            Success = true,
                            TransactionId = $"COD_{DateTime.Now:yyyyMMddHHmmss}_{request.OrderId}",
                            Message = "COD Payment Success"
                        };

                    case PaymentType.BankCard:
                        Console.WriteLine("    case PaymentType.BankCard:");
                        Console.WriteLine("      return ProcessBankCardPayment() ← Method 2");
                        // Similar logic...
                        break;

                    case PaymentType.EWallet:
                        Console.WriteLine("    case PaymentType.EWallet:");
                        Console.WriteLine("      return ProcessEWalletPayment() ← Method 3");
                        // Similar logic...
                        break;

                    // ... More cases
                }

                return new PaymentResult { Success = false };
            }

            // ✅ CÁCH MỚI: Factory Pattern (Clean & Maintainable)
            public static async Task<PaymentResult> NewWay_Factory(
                PaymentRequest request,
                PaymentType paymentType)
            {
                Console.WriteLine("\n" + new string('=', 70));
                Console.WriteLine("✅ CÁCH MỚI: Factory Pattern (Clean & Scalable)");
                Console.WriteLine(new string('=', 70));

                // 1️⃣ Factory chỉ tạo processor phù hợp
                var factory = new PaymentProcessorFactory(null);
                Console.WriteLine("\n[PaymentService.ProcessPaymentAsync]");
                Console.WriteLine($"  var processor = factory.CreateProcessor({paymentType})");

                // 2️⃣ Processor xử lý logic riêng
                IPaymentProcessor processor = paymentType switch
                {
                    PaymentType.COD => new CodPaymentProcessor(),
                    PaymentType.BankCard => new BankCardPaymentProcessor(),
                    PaymentType.EWallet => new EWalletPaymentProcessor(),
                    PaymentType.InternetBanking => new InternetBankingPaymentProcessor(),
                    PaymentType.QRCode => new QRCodePaymentProcessor(),
                    _ => throw new NotSupportedException()
                };

                Console.WriteLine($"    ↓ return new {processor.GetType().Name}()");
                Console.WriteLine($"\n  processor.ProcessAsync(request)");
                Console.WriteLine($"    ↓ Execute {processor.GetType().Name} logic");

                // 3️⃣ Delegate xử lý
                return await processor.ProcessAsync(request);
            }
        }

        /*
        ====================================================================
        VISUALIZATION: Factory Pattern Flow
        ====================================================================
        */
        public static void VisualizeFactoryFlow()
        {
            Console.WriteLine("\n" + new string('=', 70));
            Console.WriteLine("FACTORY PATTERN FLOW VISUALIZATION");
            Console.WriteLine(new string('=', 70));

            Console.WriteLine(@"
1️⃣ USER REQUESTS PAYMENT
   ┌─────────────────────────────────┐
   │ User Input:                     │
   │ - OrderId: 101                  │
   │ - PaymentMethod: COD            │
   │ - Amount: 500,000 VND           │
   └──────────┬──────────────────────┘
              │
              ↓
2️⃣ HOME CONTROLLER CALLS PAYMENT SERVICE
   ┌─────────────────────────────────┐
   │ HomeController.Checkout()       │
   │ _paymentService.ProcessPaymentAsync(request)
   └──────────┬──────────────────────┘
              │
              ↓
3️⃣ PAYMENT SERVICE USES FACTORY
   ┌─────────────────────────────────┐
   │ PaymentService                  │
   │ - Fetch PaymentMethod from DB   │
   │ - var processor =               │
   │    _factory.CreateProcessor(    │
   │      PaymentType.COD            │
   │    )                            │
   └──────────┬──────────────────────┘
              │
              ↓
4️⃣ FACTORY CREATES RIGHT PROCESSOR
   ┌─────────────────────────────────┐
   │ PaymentProcessorFactory         │
   │ switch(paymentType)             │
   │ {                               │
   │   case COD:                     │
   │     return                      │
   │   new CodPaymentProcessor()     │
   │ }                               │
   └──────────┬──────────────────────┘
              │
              ↓
5️⃣ PROCESSOR EXECUTES ITS LOGIC
   ┌─────────────────────────────────┐
   │ CodPaymentProcessor             │
   │ .ProcessAsync(request)          │
   │ {                               │
   │   Create TransactionId          │
   │   Return PaymentResult          │
   │ }                               │
   └──────────┬──────────────────────┘
              │
              ↓
6️⃣ RETURN RESULT TO CONTROLLER
   ┌─────────────────────────────────┐
   │ PaymentResult:                  │
   │ - Success: true                 │
   │ - TransactionId: COD_20250215...|
   │ - Message: Payment Success      │
   │ - PaymentStatus: Pending        │
   └─────────────────────────────────┘
");
        }

        /*
        ====================================================================
        BENEFIT VISUALIZATION
        ====================================================================
        */
        public static void ShowBenefits()
        {
            Console.WriteLine("\n" + new string('=', 70));
            Console.WriteLine("FACTORY PATTERN BENEFITS");
            Console.WriteLine(new string('=', 70));

            Console.WriteLine(@"
┌──────────────────────────────────────────────────────────────────┐
│ 1️⃣  EASY TO EXTEND                                              │
├──────────────────────────────────────────────────────────────────┤
│ ❌ OLD WAY:                                                       │
│    - Add new payment type → Modify PaymentService               │
│    - Edit switch statement → Risk breaking existing code        │
│    - Difficult to test                                          │
│                                                                  │
│ ✅ NEW WAY:                                                      │
│    - Add new payment type → Create new processor class          │
│    - Register in DI container                                   │
│    - Factory automatically handles it                           │
│    - Existing code unchanged                                    │
└──────────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────────┐
│ 2️⃣  SINGLE RESPONSIBILITY                                       │
├──────────────────────────────────────────────────────────────────┤
│ ❌ OLD WAY:                                                       │
│    PaymentService = DB lookup + COD logic + Card logic +        │
│                     EWallet logic + Banking logic + QR logic    │
│                     = 500+ lines in ONE class 😫                │
│                                                                  │
│ ✅ NEW WAY:                                                      │
│    CodPaymentProcessor = COD logic only (20 lines)              │
│    BankCardPaymentProcessor = Card logic only (30 lines)        │
│    EWalletPaymentProcessor = EWallet logic only (20 lines)      │
│    = Clear, focused, easy to understand 👍                      │
└──────────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────────┐
│ 3️⃣  TESTABILITY                                                 │
├──────────────────────────────────────────────────────────────────┤
│ ❌ OLD WAY:                                                       │
│    [Test] ProcessCODPayment → Can't isolate, depends on Service │
│    [Test] ProcessCardPayment → Can't isolate, depends on Service│
│                                                                  │
│ ✅ NEW WAY:                                                      │
│    [Test] CodPaymentProcessor.ProcessAsync() → Isolated ✅      │
│    [Test] BankCardPaymentProcessor.ProcessAsync() → Isolated ✅ │
│    [Test] PaymentProcessorFactory.CreateProcessor() → Unit Test │
│                                                                  │
│    Can mock dependencies easily                                 │
└──────────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────────┐
│ 4️⃣  FLEXIBILITY                                                 │
├──────────────────────────────────────────────────────────────────┤
│ ✅ Add ApplePayProcessor → 1 new file                           │
│ ✅ Add GooglePayProcessor → 1 new file                          │
│ ✅ Add CryptoCurrencyProcessor → 1 new file                     │
│ ✅ Remove a processor → Delete the file                         │
│ ✅ Change payment logic → Edit only that processor              │
│                                                                  │
│ No need to touch PaymentService ever again!                     │
└──────────────────────────────────────────────────────────────────┘
");
        }
    }

    // ===================================================================
    // HOW TO RUN THESE EXAMPLES
    // ===================================================================
    /*

    // Cách chạy trong Program.cs hoặc Main method:

    // EXAMPLE 1: COD Payment
    await FactoryPatternExample.Example1_CODPayment();

    // EXAMPLE 2: Bank Card Payment
    await FactoryPatternExample.Example2_BankCardPayment();

    // EXAMPLE 3: EWallet Payment
    await FactoryPatternExample.Example3_EWalletPayment();

    // EXAMPLE 4: Comparison
    await FactoryPatternExample.ComparisonOldVsNew.OldWay_DirectSwitch(
        new PaymentRequest { OrderId = 101, Amount = 500000 },
        PaymentType.COD
    );
    await FactoryPatternExample.ComparisonOldVsNew.NewWay_Factory(
        new PaymentRequest { OrderId = 101, Amount = 500000 },
        PaymentType.COD
    );

    // EXAMPLE 5: Visualization
    FactoryPatternExample.VisualizeFactoryFlow();
    FactoryPatternExample.ShowBenefits();

    */
}
