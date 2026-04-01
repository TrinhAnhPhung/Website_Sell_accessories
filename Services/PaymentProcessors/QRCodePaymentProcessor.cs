using SportsStore.Models;
using SportsStore.Services;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.PaymentProcessors
{
    /// <summary>
    /// Xử lý thanh toán QR Code
    /// Hiển thị mã QR để user quét và thanh toán
    /// </summary>
    public class QRCodePaymentProcessor : IPaymentProcessor
    {
        public PaymentType SupportedPaymentType => PaymentType.QRCode;

        public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
        {
            var random = new Random();

            return await Task.FromResult(new PaymentResult
            {
                Success = true,
                TransactionId = $"QR_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Quét mã QR để thanh toán",
                PaymentStatus = "Pending",
                QRCodeData = $"mojipay://pay?amount={request.Amount}&order={request.OrderId}"
            });
        }
    }
}
