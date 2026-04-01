using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    /// <summary>
    /// Model theo dõi trạng thái đơn hàng
    /// </summary>
    public class OrderTracking
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Mã đơn hàng")]
        public int OrderId { get; set; }

        [ForeignKey("OrderId")]
        public virtual Order Order { get; set; }

        [Required]
        [Display(Name = "Trạng thái")]
        public OrderStatus Status { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [StringLength(1000)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [StringLength(100)]
        [Display(Name = "Vị trí hiện tại")]
        public string CurrentLocation { get; set; }

        [Display(Name = "Ngày cập nhật")]
        public DateTime UpdatedDate { get; set; } = DateTime.Now;

        [StringLength(100)]
        [Display(Name = "Người cập nhật")]
        public string UpdatedBy { get; set; }

        [Display(Name = "Là trạng thái hiện tại")]
        public bool IsCurrent { get; set; } = false;

        [Display(Name = "Thời gian dự kiến")]
        public DateTime? EstimatedDate { get; set; }

        [Display(Name = "Thời gian hoàn thành thực tế")]
        public DateTime? ActualDate { get; set; }
    }

    /// <summary>
    /// Các trạng thái đơn hàng
    /// </summary>
    public enum OrderStatus
    {
        [Display(Name = "Chờ xác nhận")]
        Pending = 0,
        
        [Display(Name = "Đã xác nhận")]
        Confirmed = 1,
        
        [Display(Name = "Đang chuẩn bị")]
        Preparing = 2,
        
        [Display(Name = "Đã giao cho đơn vị vận chuyển")]
        Shipped = 3,
        
        [Display(Name = "Đang giao hàng")]
        InTransit = 4,
        
        [Display(Name = "Đã giao hàng")]
        Delivered = 5,
        
        [Display(Name = "Đã hủy")]
        Cancelled = 6,
        
        [Display(Name = "Trả hàng")]
        Returned = 7,
        
        [Display(Name = "Hoàn tiền")]
        Refunded = 8,

        // Bổ sung cho State Pattern
        [Display(Name = "Đang xử lý")]
        Processing = 9,

        [Display(Name = "Đang giao (last-mile)")]
        OutForDelivery = 10
    }
}
