using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    /// <summary>
    /// Model cho các phương thức vận chuyển
    /// </summary>
    public class ShippingMethod
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Tên phương thức")]
        public string Name { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Display(Name = "Phí vận chuyển")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Cost { get; set; }

        [Display(Name = "Thời gian giao hàng (ngày)")]
        public int DeliveryDays { get; set; }

        [Display(Name = "Thời gian giao hàng tối đa (ngày)")]
        public int MaxDeliveryDays { get; set; }

        [StringLength(255)]
        [Display(Name = "Icon")]
        public string IconUrl { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Giao hàng nhanh")]
        public bool IsExpress { get; set; } = false;

        [Display(Name = "Miễn phí từ số tiền")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? FreeShippingThreshold { get; set; }

        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; } = 0;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Tính phí vận chuyển sau khi áp dụng miễn phí
        /// </summary>
        public decimal CalculateShippingCost(decimal orderAmount)
        {
            if (FreeShippingThreshold.HasValue && orderAmount >= FreeShippingThreshold.Value)
                return 0;
            return Cost;
        }

        /// <summary>
        /// Lấy thời gian giao hàng dự kiến
        /// </summary>
        public string GetEstimatedDelivery()
        {
            var minDate = DateTime.Now.AddDays(DeliveryDays);
            var maxDate = DateTime.Now.AddDays(MaxDeliveryDays);
            
            if (DeliveryDays == MaxDeliveryDays)
                return $"{DeliveryDays} ngày";
            
            return $"{DeliveryDays}-{MaxDeliveryDays} ngày";
        }
    }
}