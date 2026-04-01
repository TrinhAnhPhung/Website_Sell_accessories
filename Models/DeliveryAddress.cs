using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    /// <summary>
    /// Model địa chỉ giao hàng với tích hợp Google Maps
    /// </summary>
    public class DeliveryAddress
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Người dùng")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual Users? User { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Tên người nhận")]
        public string? RecipientName { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string? PhoneNumber { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Địa chỉ chi tiết")]
        public string? FullAddress { get; set; }

        [StringLength(100)]
        [Display(Name = "Tỉnh/Thành phố")]
        public string? Province { get; set; }

        [StringLength(100)]
        [Display(Name = "Quận/Huyện")]
        public string? District { get; set; }

        [StringLength(100)]
        [Display(Name = "Phường/Xã")]
        public string? Ward { get; set; }

        [StringLength(20)]
        [Display(Name = "Mã bưu điện")]
        public string? PostalCode { get; set; }

        [Display(Name = "Vĩ độ")]
        [Column(TypeName = "decimal(10,8)")]
        public decimal? Latitude { get; set; }

        [Display(Name = "Kinh độ")]
        [Column(TypeName = "decimal(11,8)")]
        public decimal? Longitude { get; set; }

        [StringLength(1000)]
        [Display(Name = "Google Places ID")]
        public string? GooglePlaceId { get; set; }

        [StringLength(500)]
        [Display(Name = "Địa chỉ được format bởi Google")]
        public string? GoogleFormattedAddress { get; set; }

        [Display(Name = "Là địa chỉ mặc định")]
        public bool IsDefault { get; set; } = false;

        [Required]
        [Display(Name = "Loại địa chỉ")]
        public AddressType AddressType { get; set; } = AddressType.Home;

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string? Notes { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Ngày cập nhật")]
        public DateTime UpdatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Lấy địa chỉ đầy đủ để hiển thị
        /// </summary>
        public string GetDisplayAddress()
        {
            var parts = new[] { FullAddress, Ward, District, Province };
            return string.Join(", ", Array.FindAll(parts, s => !string.IsNullOrEmpty(s)));
        }

        /// <summary>
        /// Tạo URL Google Maps
        /// </summary>
        public string GetGoogleMapsUrl()
        {
            if (Latitude.HasValue && Longitude.HasValue)
            {
                return $"https://www.google.com/maps?q={Latitude},{Longitude}";
            }
            return $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(GetDisplayAddress())}";
        }

        /// <summary>
        /// Kiểm tra địa chỉ có tọa độ GPS không
        /// </summary>
        public bool HasCoordinates()
        {
            return Latitude.HasValue && Longitude.HasValue;
        }
    }

    /// <summary>
    /// Loại địa chỉ
    /// </summary>
    public enum AddressType
    {
        [Display(Name = "Nhà riêng")]
        Home = 0,
        
        [Display(Name = "Văn phòng")]
        Office = 1,
        
        [Display(Name = "Khác")]
        Other = 2
    }
}
