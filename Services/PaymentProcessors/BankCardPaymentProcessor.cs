using SportsStore.Models;
using SportsStore.Services;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.PaymentProcessors
{
    /// <summary>
    /// Xử lý thanh toán bằng thẻ ngân hàng
    /// Mô phỏng giao dịch với 90% thành công
    /// </summary>
    public class BankCardPaymentProcessor : IPaymentProcessor
    {
        public PaymentType SupportedPaymentType => PaymentType.BankCard;

        public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
        {
            // Validate card number
            if (string.IsNullOrEmpty(request.CardNumber) || request.CardNumber.Length < 16)
                return new PaymentResult
                {
                    Success = false,
                    Message = "Số thẻ không hợp lệ",
                    PaymentStatus = "Failed"
                };

            // Mô phỏng giao dịch thành công 90%
            var random = new Random();
            if (random.NextDouble() > 0.9)
            {
                return await Task.FromResult(new PaymentResult
                {
                    Success = false,
                    Message = "Giao dịch thất bại. Vui lòng thử lại.",
                    PaymentStatus = "Failed"
                });
            }

            return await Task.FromResult(new PaymentResult
            {
                Success = true,
                TransactionId = $"CARD_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Thanh toán thẻ thành công",
                PaymentStatus = "Paid"
            });
        }
    }
}
