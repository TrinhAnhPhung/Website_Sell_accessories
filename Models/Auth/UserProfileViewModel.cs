using System;
using System.ComponentModel.DataAnnotations;

namespace SportsStore.Models
{
    public class UserProfileViewModel
    {
        public int idUser { get; set; }

        [Required(ErrorMessage = "Họ là bắt buộc")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Tên là bắt buộc")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Ngày sinh là bắt buộc")]
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Required(ErrorMessage = "Email là bắt buộc")]
        public string email { get; set; }

        [Required(ErrorMessage = "Điện thoại là bắt buộc")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Địa chỉ là bắt buộc")]
        public string Address { get; set; }

        [Required(ErrorMessage = "Tỉnh/Thành phố là bắt buộc")]
        public string Province { get; set; }

        [Required(ErrorMessage = "Quận/Huyện là bắt buộc")]
        public string District { get; set; }

        // Chỉ dùng để hiển thị, không lưu DB
        public string FullName => $"{FirstName} {LastName}";
    }
}
