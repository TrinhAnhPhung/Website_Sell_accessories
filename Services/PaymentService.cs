using Microsoft.EntityFrameworkCore;
using SportsStore.Models;
using SportsStore.Services.PaymentProcessors;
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
        private readonly PaymentProcessorFactory _factory;
        private readonly string _encryptionKey;

        public PaymentService(DB_Entities context, IConfiguration configuration, PaymentProcessorFactory factory)
        {
            _context = context;
            _configuration = configuration;
            _factory = factory;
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

                // Factory Pattern: Tạo processor phù hợp dựa trên payment type
                var processor = _factory.CreateProcessor(paymentMethod.PaymentType);
                return await processor.ProcessAsync(request);
            }
            catch (Exception ex)
            {
                return new PaymentResult { Success = false, Message = $"Lỗi xử lý thanh toán: {ex.Message}" };
            }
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
