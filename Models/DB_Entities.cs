using Microsoft.EntityFrameworkCore; // Sửa using
using SportsStore.Models; // Giữ lại namespace model của bạn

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

        // SỬA ONMODELCREATING
        protected override void OnModelCreating(ModelBuilder modelBuilder) // Dùng ModelBuilder
        {
            modelBuilder.Entity<Users>().ToTable("Users");

            // Trong EF Core, tên bảng mặc định sẽ không bị số nhiều hóa,
            // nên dòng lệnh "Remove<Pluralizing...>" không cần thiết nữa.

            base.OnModelCreating(modelBuilder);
        }
    }
}