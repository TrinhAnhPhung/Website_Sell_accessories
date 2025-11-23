using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    /// <summary>
    /// Model cho các phương thức thanh toán
    /// </summary>
    public class PaymentMethod
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Tên phương thức")]
        public string Name { get; set; }

        [Required]
        [Display(Name = "Loại thanh toán")]
        public PaymentType PaymentType { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [StringLength(255)]
        [Display(Name = "Icon")]
        public string IconUrl { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Phí thanh toán (%)")]
        [Column(TypeName = "decimal(5,2)")]
        public decimal FeePercentage { get; set; } = 0;

        [Display(Name = "Phí cố định")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal FixedFee { get; set; } = 0;

        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; } = 0;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Tính phí thanh toán
        /// </summary>
        public decimal CalculateFee(decimal orderAmount)
        {
            return (orderAmount * FeePercentage / 100) + FixedFee;
        }
    }

    /// <summary>
    /// Các loại phương thức thanh toán
    /// </summary>
    public enum PaymentType
    {
        [Display(Name = "Tiền mặt khi nhận hàng")]
        COD = 0,
        
        [Display(Name = "Thẻ ngân hàng")]
        BankCard = 1,
        
        [Display(Name = "Ví điện tử")]
        EWallet = 2,
        
        [Display(Name = "Internet Banking")]
        InternetBanking = 3,
        
        [Display(Name = "QR Code")]
        QRCode = 4
    }
}