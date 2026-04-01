using SportsStore.Models;
using SportsStore.Services;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.PaymentProcessors
{
    /// <summary>
    /// Xử lý thanh toán COD (Cash on Delivery - Thanh toán khi nhận hàng)
    /// </summary>
    public class CodPaymentProcessor : IPaymentProcessor
    {
        public PaymentType SupportedPaymentType => PaymentType.COD;

        public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
        {
            // COD không cần xử lý thanh toán ngay, chỉ tạo giao dịch pending
            return await Task.FromResult(new PaymentResult
            {
                Success = true,
                TransactionId = $"COD_{DateTime.Now:yyyyMMddHHmmss}_{request.OrderId}",
                Message = "Đặt hàng thành công. Thanh toán khi nhận hàng.",
                PaymentStatus = "Pending"
            });
        }
    }
}
