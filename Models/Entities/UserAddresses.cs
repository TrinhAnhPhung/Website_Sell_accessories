using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models.Entities
{
    public class UserAddress
    {
        [Key] // Đánh dấu AddressID là khóa chính
        public int AddressID { get; set; }

        public int UserID { get; set; }  // FK to Users

        public string ReceiverName { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string City { get; set; }  // Tên cột lưu tỉnh/thành phố
        public bool IsDefault { get; set; }
        public string District { get; set; }  // Đảm bảo rằng trường District có trong model
    }
}
