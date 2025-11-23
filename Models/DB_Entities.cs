using Microsoft.EntityFrameworkCore; // Sửa using
using SportsStore.Models; // Giữ lại namespace model của bạn
using SportsStore.Models.Entities;

namespace SportsStore.Models
{
    // Tên lớp vẫn là DB_Entities
    public class DB_Entities : DbContext
    {
        // SỬA CONSTRUCTOR: Đây là cách đúng của EF Core
        // Nó nhận cấu hình (bao gồm connection string) từ file Program.cs
        public DB_Entities(DbContextOptions<DB_Entities> options) : base(options)
        {
        }

        public DbSet<Users> Users { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<FavoriteProduct> FavoriteProducts { get; set; }
        public virtual DbSet<UserAddress> UserAddresses { get; set; }
        public DbSet<DiscountCode> DiscountCodes { get; set; } // Bảng đã tồn tại
        
        // Thêm các DbSet mới cho hệ thống thanh toán & vận chuyển
        public DbSet<PaymentMethod> PaymentMethods { get; set; }
        public DbSet<ShippingMethod> ShippingMethods { get; set; }
        public DbSet<OrderTracking> OrderTrackings { get; set; }
        public DbSet<SavedPaymentMethod> SavedPaymentMethods { get; set; }
        public DbSet<DeliveryAddress> DeliveryAddresses { get; set; }
        public DbSet<PushNotification> PushNotifications { get; set; }
        public DbSet<UserDeviceToken> UserDeviceTokens { get; set; }
        
        // SỬA ONMODELCREATING
        protected override void OnModelCreating(ModelBuilder modelBuilder) // Dùng ModelBuilder
        {
            modelBuilder.Entity<Users>().ToTable("Users");
            
            // Cấu hình cột Role - nếu database có cả RoleID và Role, ưu tiên Role
            modelBuilder.Entity<Users>()
                .Property(u => u.Role)
                .HasColumnName("Role")
                .HasMaxLength(50);
            
            // Bỏ qua RoleID nếu không sử dụng
            modelBuilder.Entity<Users>()
                .Ignore(u => u.RoleID);
            
            modelBuilder.Entity<Order>().ToTable("Orders");
            modelBuilder.Entity<OrderDetail>().ToTable("OrderDetails");
            modelBuilder.Entity<Product>().ToTable("Products");

            // Trong EF Core, tên bảng mặc định sẽ không bị số nhiều hóa,
            // nên dòng lệnh "Remove<Pluralizing...>" không cần thiết nữa.

            base.OnModelCreating(modelBuilder);
        }
    }
}