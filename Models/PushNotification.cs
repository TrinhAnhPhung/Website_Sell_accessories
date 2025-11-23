using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    /// <summary>
    /// Model cho hệ thống thông báo đẩy
    /// </summary>
    public class PushNotification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Người dùng")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [Display(Name = "Đơn hàng liên quan")]
        public int? OrderId { get; set; }

        [ForeignKey("OrderId")]
        public virtual Order Order { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Tiêu đề")]
        public string Title { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Nội dung")]
        public string Message { get; set; }

        [StringLength(1000)]
        [Display(Name = "Dữ liệu bổ sung")]
        public string Data { get; set; }

        [Required]
        [Display(Name = "Loại thông báo")]
        public NotificationType Type { get; set; }

        [Display(Name = "Độ ưu tiên")]
        public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;

        [StringLength(255)]
        [Display(Name = "Icon")]
        public string Icon { get; set; }

        [StringLength(500)]
        [Display(Name = "URL hành động")]
        public string ActionUrl { get; set; }

        [Display(Name = "Đã gửi")]
        public bool IsSent { get; set; } = false;

        [Display(Name = "Đã đọc")]
        public bool IsRead { get; set; } = false;

        [Display(Name = "Thời gian tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Thời gian gửi")]
        public DateTime? SentDate { get; set; }

        [Display(Name = "Thời gian đọc")]
        public DateTime? ReadDate { get; set; }

        [Display(Name = "Thời gian hết hạn")]
        public DateTime? ExpiryDate { get; set; }

        [StringLength(200)]
        [Display(Name = "Device Token")]
        public string DeviceToken { get; set; }

        [StringLength(50)]
        [Display(Name = "Platform")]
        public string Platform { get; set; }

        [StringLength(500)]
        [Display(Name = "Lỗi gửi (nếu có)")]
        public string ErrorMessage { get; set; }

        [Display(Name = "Số lần thử gửi")]
        public int RetryCount { get; set; } = 0;

        /// <summary>
        /// Kiểm tra thông báo có hết hạn không
        /// </summary>
        public bool IsExpired()
        {
            return ExpiryDate.HasValue && DateTime.Now > ExpiryDate.Value;
        }

        /// <summary>
        /// Đánh dấu đã đọc
        /// </summary>
        public void MarkAsRead()
        {
            IsRead = true;
            ReadDate = DateTime.Now;
        }

        /// <summary>
        /// Đánh dấu đã gửi
        /// </summary>
        public void MarkAsSent()
        {
            IsSent = true;
            SentDate = DateTime.Now;
        }
    }

    /// <summary>
    /// Loại thông báo
    /// </summary>
    public enum NotificationType
    {
        [Display(Name = "Cập nhật đơn hàng")]
        OrderUpdate = 0,
        
        [Display(Name = "Khuyến mãi")]
        Promotion = 1,
        
        [Display(Name = "Sản phẩm mới")]
        NewProduct = 2,
        
        [Display(Name = "Thanh toán")]
        Payment = 3,
        
        [Display(Name = "Vận chuyển")]
        Shipping = 4,
        
        [Display(Name = "Hệ thống")]
        System = 5,
        
        [Display(Name = "Khác")]
        Other = 6
    }

    /// <summary>
    /// Độ ưu tiên thông báo
    /// </summary>
    public enum NotificationPriority
    {
        [Display(Name = "Thấp")]
        Low = 0,
        
        [Display(Name = "Bình thường")]
        Normal = 1,
        
        [Display(Name = "Cao")]
        High = 2,
        
        [Display(Name = "Khẩn cấp")]
        Critical = 3
    }

    /// <summary>
    /// Model lưu device tokens cho push notifications
    /// </summary>
    public class UserDeviceToken
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Người dùng")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual Users User { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Device Token")]
        public string DeviceToken { get; set; }

        [StringLength(50)]
        [Display(Name = "Platform")]
        public string Platform { get; set; } // "web", "android", "ios"

        [StringLength(200)]
        [Display(Name = "User Agent")]
        public string UserAgent { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Lần cuối hoạt động")]
        public DateTime LastActiveDate { get; set; } = DateTime.Now;
    }
}