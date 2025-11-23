using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography;
using System.Text;

namespace SportsStore.Models
{
    /// <summary>
    /// Model lưu thông tin thanh toán đã mã hóa an toàn
    /// </summary>
    public class SavedPaymentMethod
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Người dùng")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [Required]
        [Display(Name = "Phương thức thanh toán")]
        public int PaymentMethodId { get; set; }

        [ForeignKey("PaymentMethodId")]
        public virtual PaymentMethod PaymentMethod { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Tên hiển thị")]
        public string DisplayName { get; set; }

        [StringLength(500)]
        [Display(Name = "Thông tin mã hóa")]
        public string EncryptedData { get; set; }

        [StringLength(20)]
        [Display(Name = "4 số cuối")]
        public string LastFourDigits { get; set; }

        [StringLength(50)]
        [Display(Name = "Loại thẻ")]
        public string CardType { get; set; }

        [StringLength(10)]
        [Display(Name = "Tháng hết hạn")]
        public string ExpiryMonth { get; set; }

        [StringLength(10)]
        [Display(Name = "Năm hết hạn")]
        public string ExpiryYear { get; set; }

        [Display(Name = "Là mặc định")]
        public bool IsDefault { get; set; } = false;

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Ngày cập nhật cuối")]
        public DateTime LastUsedDate { get; set; }

        /// <summary>
        /// Kiểm tra thẻ có hết hạn không
        /// </summary>
        public bool IsExpired()
        {
            if (string.IsNullOrEmpty(ExpiryMonth) || string.IsNullOrEmpty(ExpiryYear))
                return false;

            if (int.TryParse(ExpiryMonth, out int month) && int.TryParse(ExpiryYear, out int year))
            {
                var expiryDate = new DateTime(year, month, 1).AddMonths(1).AddDays(-1);
                return DateTime.Now > expiryDate;
            }
            
            return false;
        }

        /// <summary>
        /// Mã hóa dữ liệu nhạy cảm
        /// </summary>
        public static string EncryptSensitiveData(string data, string key)
        {
            if (string.IsNullOrEmpty(data)) return string.Empty;
            
            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(key.PadRight(32).Substring(0, 32));
                aes.IV = new byte[16]; // Zero IV for simplicity, should be random in production
                
                using (var encryptor = aes.CreateEncryptor())
                {
                    var dataBytes = Encoding.UTF8.GetBytes(data);
                    var encrypted = encryptor.TransformFinalBlock(dataBytes, 0, dataBytes.Length);
                    return Convert.ToBase64String(encrypted);
                }
            }
        }

        /// <summary>
        /// Giải mã dữ liệu nhạy cảm
        /// </summary>
        public static string DecryptSensitiveData(string encryptedData, string key)
        {
            if (string.IsNullOrEmpty(encryptedData)) return string.Empty;
            
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.Key = Encoding.UTF8.GetBytes(key.PadRight(32).Substring(0, 32));
                    aes.IV = new byte[16];
                    
                    using (var decryptor = aes.CreateDecryptor())
                    {
                        var encryptedBytes = Convert.FromBase64String(encryptedData);
                        var decrypted = decryptor.TransformFinalBlock(encryptedBytes, 0, encryptedBytes.Length);
                        return Encoding.UTF8.GetString(decrypted);
                    }
                }
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}