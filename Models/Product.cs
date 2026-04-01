using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SportsStore.Models {

    public class Product
    {
        // Các thuộc tính có sẵn (ID, Name, Description, Price, Category)
        public long ProductID { get; set; }
        
        [StringLength(200)]
        public string? Name { get; set; }
        
        [StringLength(1000)]
        public string? Description { get; set; }
        
        public decimal Price { get; set; }
        
        [StringLength(100)]
        public string? Category { get; set; } // Giữ lại Category để phân loại

        // Thêm các thuộc tính mới theo cấu trúc SQL
        // Thêm các thuộc tính mới
        [StringLength(50)]
        public string? SKU { get; set; } // Mã sản phẩm (ví dụ: B.110)
        
        [StringLength(50)]
        public string? Color { get; set; } // Màu sắc (ví dụ: Kem, Hồng)
        
        [StringLength(100)]
        public string? Dimensions { get; set; } // Kích thước (ví dụ: 32x38)
        
        [StringLength(500)]
        public string? ImageUrl { get; set; } // Đường dẫn tới hình ảnh

        // Thuộc tính tùy chọn, có thể không cần nếu không dùng trong Entity Framework
        // public int StockQuantity { get; set; }
        // public DateTime DateAdded { get; set; }
    }

}
