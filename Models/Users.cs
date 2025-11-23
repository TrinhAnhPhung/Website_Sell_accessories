using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models
{
    public class Users
    {
        [Key]
        public int idUser { get; set; }
        public string email { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string password { get; set; }
        [NotMapped]
        public string confirmPassword { get; set; }
        
        // Cột Role trong database (nếu có)
        [Column("Role")]
        public string Role { get; set; } = "User"; // Mặc định là User, có thể là Admin, User, Manager
        
        // RoleID từ database (nếu có, không dùng trong code)
        [NotMapped]
        public int? RoleID { get; set; }

        // Thông tin hồ sơ bổ sung
        [Column(TypeName = "date")]
        public DateTime? DateOfBirth { get; set; }
        
        [StringLength(20)]
        public string Phone { get; set; }
        
        [StringLength(100)]
        public string Province { get; set; }
        
        [StringLength(100)]
        public string District { get; set; }
        
        [StringLength(500)]
        public string Address { get; set; }

        // Ảnh đại diện
        [StringLength(500)]
        public string AvatarUrl { get; set; }

        public string FullName()
        {
            var firstName = this.FirstName ?? "";
            var lastName = this.LastName ?? "";
            return (firstName + " " + lastName).Trim();
        }
    }
}
