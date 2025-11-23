using Microsoft.EntityFrameworkCore;
using SportsStore.Models;
using System.Text.Json;

namespace SportsStore.Services
{
    /// <summary>
    /// Service xử lý thanh toán
    /// </summary>
    public interface IPaymentService
    {
        Task<List<PaymentMethod>> GetActivePaymentMethodsAsync();
        Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request);
        Task<bool> SavePaymentMethodAsync(int userId, SavedPaymentMethod paymentMethod);
        Task<List<SavedPaymentMethod>> GetUserPaymentMethodsAsync(int userId);
        Task<bool> DeleteSavedPaymentMethodAsync(int paymentMethodId);
        Task<string> GeneratePaymentUrlAsync(PaymentRequest request);
    }

    public class PaymentService : IPaymentService
    {
        private readonly DB_Entities _context;
        private readonly IConfiguration _configuration;
        private readonly string _encryptionKey;

        public PaymentService(DB_Entities context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
            _encryptionKey = _configuration["PaymentEncryptionKey"] ?? "MojiGiftStore2024SecureKey123456";
        }

        public async Task<List<PaymentMethod>> GetActivePaymentMethodsAsync()
        {
            return await _context.PaymentMethods
                .Where(pm => pm.IsActive)
                .OrderBy(pm => pm.DisplayOrder)
                .ToListAsync();
        }

        public async Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request)
        {
            try
            {
                var paymentMethod = await _context.PaymentMethods
                    .FirstOrDefaultAsync(pm => pm.Id == request.PaymentMethodId);

                if (paymentMethod == null)
                    return new PaymentResult { Success = false, Message = "Phương thức thanh toán không hợp lệ" };

                switch (paymentMethod.PaymentType)
                {
                    case PaymentType.COD:
                        return await ProcessCODPayment(request);
                    case PaymentType.BankCard:
                        return await ProcessBankCardPayment(request);
                    case PaymentType.EWallet:
                        return await ProcessEWalletPayment(request);
                    case PaymentType.InternetBanking:
                        return await ProcessInternetBankingPayment(request);
                    case PaymentType.QRCode:
                        return await ProcessQRCodePayment(request);
                    default:
                        return new PaymentResult { Success = false, Message = "Phương thức thanh toán không được hỗ trợ" };
                }
            }
            catch (Exception ex)
            {
                return new PaymentResult { Success = false, Message = $"Lỗi xử lý thanh toán: {ex.Message}" };
            }
        }

        private async Task<PaymentResult> ProcessCODPayment(PaymentRequest request)
        {
            // COD không cần xử lý thanh toán ngay
            return new PaymentResult
            {
                Success = true,
                TransactionId = $"COD_{DateTime.Now:yyyyMMddHHmmss}_{request.OrderId}",
                Message = "Đặt hàng thành công. Thanh toán khi nhận hàng.",
                PaymentStatus = "Pending"
            };
        }

        private async Task<PaymentResult> ProcessBankCardPayment(PaymentRequest request)
        {
            // Mô phỏng xử lý thẻ ngân hàng
            // Trong thực tế, sẽ tích hợp với các cổng thanh toán như VNPay, MoMo, etc.
            
            if (string.IsNullOrEmpty(request.CardNumber) || request.CardNumber.Length < 16)
                return new PaymentResult { Success = false, Message = "Số thẻ không hợp lệ" };

            // Mô phỏng giao dịch thành công 90%
            var random = new Random();
            if (random.NextDouble() > 0.9)
            {
                return new PaymentResult 
                { 
                    Success = false, 
                    Message = "Giao dịch thất bại. Vui lòng thử lại.",
                    PaymentStatus = "Failed"
                };
            }

            return new PaymentResult
            {
                Success = true,
                TransactionId = $"CARD_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Thanh toán thẻ thành công",
                PaymentStatus = "Paid"
            };
        }

        private async Task<PaymentResult> ProcessEWalletPayment(PaymentRequest request)
        {
            // Mô phỏng thanh toán ví điện tử (MoMo, ZaloPay, etc.)
            var random = new Random();
            
            return new PaymentResult
            {
                Success = true,
                TransactionId = $"EWALLET_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Chuyển hướng đến ví điện tử để thanh toán",
                PaymentStatus = "Pending",
                RedirectUrl = $"/Payment/EWalletCallback?orderId={request.OrderId}"
            };
        }

        private async Task<PaymentResult> ProcessInternetBankingPayment(PaymentRequest request)
        {
            // Mô phỏng Internet Banking
            var random = new Random();
            
            return new PaymentResult
            {
                Success = true,
                TransactionId = $"IB_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Chuyển hướng đến ngân hàng để thanh toán",
                PaymentStatus = "Pending",
                RedirectUrl = $"/Payment/BankCallback?orderId={request.OrderId}"
            };
        }

        private async Task<PaymentResult> ProcessQRCodePayment(PaymentRequest request)
        {
            // Mô phỏng thanh toán QR Code
            var random = new Random();
            
            return new PaymentResult
            {
                Success = true,
                TransactionId = $"QR_{DateTime.Now:yyyyMMddHHmmss}_{random.Next(1000, 9999)}",
                Message = "Quét mã QR để thanh toán",
                PaymentStatus = "Pending",
                QRCodeData = $"mojipay://pay?amount={request.Amount}&order={request.OrderId}"
            };
        }

        public async Task<bool> SavePaymentMethodAsync(int userId, SavedPaymentMethod paymentMethod)
        {
            try
            {
                // Mã hóa thông tin nhạy cảm
                if (!string.IsNullOrEmpty(paymentMethod.EncryptedData))
                {
                    paymentMethod.EncryptedData = SavedPaymentMethod.EncryptSensitiveData(
                        paymentMethod.EncryptedData, _encryptionKey);
                }

                paymentMethod.UserId = userId;
                paymentMethod.CreatedDate = DateTime.Now;

                _context.SavedPaymentMethods.Add(paymentMethod);
                return await _context.SaveChangesAsync() > 0;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<SavedPaymentMethod>> GetUserPaymentMethodsAsync(int userId)
        {
            return await _context.SavedPaymentMethods
                .Include(spm => spm.PaymentMethod)
                .Where(spm => spm.UserId == userId && spm.IsActive)
                .OrderByDescending(spm => spm.IsDefault)
                .ThenBy(spm => spm.CreatedDate)
                .ToListAsync();
        }

        public async Task<bool> DeleteSavedPaymentMethodAsync(int paymentMethodId)
        {
            try
            {
                var paymentMethod = await _context.SavedPaymentMethods
                    .FirstOrDefaultAsync(spm => spm.Id == paymentMethodId);

                if (paymentMethod != null)
                {
                    paymentMethod.IsActive = false;
                    return await _context.SaveChangesAsync() > 0;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        public async Task<string> GeneratePaymentUrlAsync(PaymentRequest request)
        {
            var paymentMethod = await _context.PaymentMethods
                .FirstOrDefaultAsync(pm => pm.Id == request.PaymentMethodId);

            if (paymentMethod == null)
                return string.Empty;

            // Tạo URL thanh toán dựa trên loại phương thức
            var baseUrl = _configuration["BaseUrl"] ?? "https://localhost:5000";
            
            return paymentMethod.PaymentType switch
            {
                PaymentType.EWallet => $"{baseUrl}/Payment/EWallet?orderId={request.OrderId}&amount={request.Amount}",
                PaymentType.InternetBanking => $"{baseUrl}/Payment/Banking?orderId={request.OrderId}&amount={request.Amount}",
                PaymentType.QRCode => $"{baseUrl}/Payment/QRCode?orderId={request.OrderId}&amount={request.Amount}",
                _ => $"{baseUrl}/Payment/Process?orderId={request.OrderId}"
            };
        }
    }

    // DTOs
    public class PaymentRequest
    {
        public int OrderId { get; set; }
        public int PaymentMethodId { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "VND";
        public string CardNumber { get; set; }
        public string CardholderName { get; set; }
        public string ExpiryMonth { get; set; }
        public string ExpiryYear { get; set; }
        public string CVV { get; set; }
        public bool SaveCard { get; set; } = false;
        public int UserId { get; set; }
        public string ReturnUrl { get; set; }
        public string Description { get; set; }
    }

    public class PaymentResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string TransactionId { get; set; }
        public string PaymentStatus { get; set; }  // Changed from PaymentStatus enum to string
        public string RedirectUrl { get; set; }
        public string QRCodeData { get; set; }
        public decimal Fee { get; set; }
        public string ErrorCode { get; set; }
    }
}
