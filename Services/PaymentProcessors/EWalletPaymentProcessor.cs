using SportsStore.Models;
using SportsStore.Services;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.PaymentProcessors
{
    /// <summary>
    /// Xử lý thanh toán ví điện tử (MoMo, ZaloPay, etc.)
    /// Chuyển hướng đến trang thanh toán bên thứ 3
    /// </summary>
    public class EWalletPaymentProcessor : IPaymentProcessor
    {
        public PaymentType SupportedPaymentType => PaymentType.EWallet;

        public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
        {
            var random = new Random();

            return await Task.FromResult(new PaymentResult
            {
                Success = true,
                TransactionId = $"EWALLET_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Chuyển hướng đến ví điện tử để thanh toán",
                PaymentStatus = "Pending",
                RedirectUrl = $"/Payment/EWalletCallback?orderId={request.OrderId}"
            });
        }
    }
}
