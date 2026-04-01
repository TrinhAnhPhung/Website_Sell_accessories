using SportsStore.Models;
using SportsStore.Services;

namespace SportsStore.Services.Interfaces
{
    /// <summary>
    /// Interface định nghĩa hợp đồng cho các payment processor
    /// Mỗi loại thanh toán sẽ implement interface này
    /// </summary>
    public interface IPaymentProcessor
    {
        /// <summary>
        /// Loại thanh toán mà processor này hỗ trợ
        /// </summary>
        PaymentType SupportedPaymentType { get; }

        /// <summary>
        /// Xử lý thanh toán theo loại payment type
        /// </summary>
        /// <param name="request">Thông tin yêu cầu thanh toán</param>
        /// <returns>Kết quả xử lý thanh toán</returns>
        Task<PaymentResult> ProcessAsync(PaymentRequest request);
    }
}
