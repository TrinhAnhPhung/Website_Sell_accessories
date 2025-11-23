using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    /// <summary>
    /// Model mã giảm giá - quản lý các mã khuyến mãi cho website
    /// </summary>
    public class DiscountCode
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Mã giảm giá")]
        public string Code { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Required]
        [Display(Name = "Loại giảm giá")]
        public DiscountType DiscountType { get; set; }

        [Required]
        [Display(Name = "Giá trị giảm")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountValue { get; set; }

        [Display(Name = "Giá trị đơn hàng tối thiểu")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? MinOrderValue { get; set; }

        [Display(Name = "Giảm tối đa")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? MaxDiscountAmount { get; set; }

        [Required]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "Ngày kết thúc")]
        public DateTime EndDate { get; set; }

        [Display(Name = "Số lượng sử dụng")]
        public int? UsageLimit { get; set; }

        [Display(Name = "Đã sử dụng")]
        public int UsedCount { get; set; } = 0;

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Kiểm tra mã giảm giá có còn hiệu lực không
        /// </summary>
        public bool IsValid()
        {
            var now = DateTime.Now;
            return IsActive 
                   && now >= StartDate 
                   && now <= EndDate 
                   && (UsageLimit == null || UsedCount < UsageLimit);
        }

        /// <summary>
        /// Tính toán số tiền được giảm
        /// </summary>
        /// <param name="orderTotal">Tổng tiền đơn hàng</param>
        /// <returns>Số tiền được giảm</returns>
        public decimal CalculateDiscount(decimal orderTotal)
        {
            if (!IsValid()) return 0;
            
            if (MinOrderValue.HasValue && orderTotal < MinOrderValue.Value)
                return 0;

            decimal discountAmount = 0;
            
            if (DiscountType == DiscountType.Percentage)
            {
                discountAmount = orderTotal * (DiscountValue / 100);
            }
            else if (DiscountType == DiscountType.FixedAmount)
            {
                discountAmount = DiscountValue;
            }

            // Áp dụng giảm tối đa nếu có
            if (MaxDiscountAmount.HasValue && discountAmount > MaxDiscountAmount.Value)
            {
                discountAmount = MaxDiscountAmount.Value;
            }

            // Không được giảm quá tổng tiền
            if (discountAmount > orderTotal)
            {
                discountAmount = orderTotal;
            }

            return discountAmount;
        }
    }

    /// <summary>
    /// Loại mã giảm giá
    /// </summary>
    public enum DiscountType
    {
        [Display(Name = "Phần trăm")]
        Percentage = 0,
        
        [Display(Name = "Số tiền cố định")]
        FixedAmount = 1
    }
}