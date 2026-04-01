using SportsStore.Models;
using SportsStore.Services;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.PaymentProcessors
{
    /// <summary>
    /// Xử lý thanh toán Internet Banking
    /// Chuyển hướng đến cổng thanh toán ngân hàng
    /// </summary>
    public class InternetBankingPaymentProcessor : IPaymentProcessor
    {
        public PaymentType SupportedPaymentType => PaymentType.InternetBanking;

        public async Task<PaymentResult> ProcessAsync(PaymentRequest request)
        {
            var random = new Random();

            return await Task.FromResult(new PaymentResult
            {
                Success = true,
                TransactionId = $"IB_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Chuyển hướng đến ngân hàng để thanh toán",
                PaymentStatus = "Pending",
                RedirectUrl = $"/Payment/BankCallback?orderId={request.OrderId}"
            });
        }
    }
}
