using SportsStore.Models;
using SportsStore.Services.Interfaces;

namespace SportsStore.Services.PaymentProcessors
{
    /// <summary>
    /// Factory Pattern: Tạo Payment Processor phù hợp dựa trên PaymentType
    /// Tập trung hóa logic tạo payment processors
    /// </summary>
    public class PaymentProcessorFactory
    {
        private readonly IServiceProvider _serviceProvider;

        public PaymentProcessorFactory(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Tạo payment processor cho loại thanh toán cụ thể
        /// </summary>
        /// <param name="paymentType">Loại thanh toán</param>
        /// <returns>Payment processor tương ứng</returns>
        /// <exception cref="NotSupportedException">Khi loại thanh toán không được hỗ trợ</exception>
        public IPaymentProcessor CreateProcessor(PaymentType paymentType)
        {
            return paymentType switch
            {
                PaymentType.COD => _serviceProvider.GetRequiredService<CodPaymentProcessor>(),
                PaymentType.BankCard => _serviceProvider.GetRequiredService<BankCardPaymentProcessor>(),
                PaymentType.EWallet => _serviceProvider.GetRequiredService<EWalletPaymentProcessor>(),
                PaymentType.InternetBanking => _serviceProvider.GetRequiredService<InternetBankingPaymentProcessor>(),
                PaymentType.QRCode => _serviceProvider.GetRequiredService<QRCodePaymentProcessor>(),
                _ => throw new NotSupportedException($"Loại thanh toán {paymentType} không được hỗ trợ")
            };
        }
    }
}
