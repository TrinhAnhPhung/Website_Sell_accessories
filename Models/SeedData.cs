using Microsoft.EntityFrameworkCore;
using System;
using System.Security.Cryptography;
using System.Text;

namespace SportsStore.Models
{
    public static class SeedData
    {
        // Phương thức băm MD5 (giống HomeController)
        private static string GetMD5(string str)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] fromData = Encoding.UTF8.GetBytes(str);
                byte[] targetData = md5.ComputeHash(fromData);
                return BitConverter.ToString(targetData).Replace("-", "").ToLower();
            }
        }
        public static void EnsurePopulated(IApplicationBuilder app)
        {
            StoreDbContext context = app.ApplicationServices
                .CreateScope().ServiceProvider.GetRequiredService<StoreDbContext>();

            // Đảm bảo các cột mới (SKU, Color, Dimensions, ImageUrl) tồn tại trước khi truy vấn Products
            // Điều này giúp tránh lỗi "Invalid column name 'SKU'" khi database đã có sẵn nhưng schema chưa cập nhật.
            try
            {
                context.Database.ExecuteSqlRaw(@"
                    IF COL_LENGTH('dbo.Products', 'SKU') IS NULL
                        ALTER TABLE [dbo].[Products] ADD [SKU] nvarchar(50) NULL;
                    IF COL_LENGTH('dbo.Products', 'Color') IS NULL
                        ALTER TABLE [dbo].[Products] ADD [Color] nvarchar(50) NULL;
                    IF COL_LENGTH('dbo.Products', 'Dimensions') IS NULL
                        ALTER TABLE [dbo].[Products] ADD [Dimensions] nvarchar(100) NULL;
                    IF COL_LENGTH('dbo.Products', 'ImageUrl') IS NULL
                        ALTER TABLE [dbo].[Products] ADD [ImageUrl] nvarchar(500) NULL;
                ");
            }
            catch (Exception ex)
            {
                // Log và tiếp tục để không làm sập ứng dụng
                System.Diagnostics.Debug.WriteLine($"Schema check warning: {ex.Message}");
            }

            // Chỉ chạy migrations nếu có pending migrations
            // Nếu bảng đã tồn tại, bỏ qua lỗi và tiếp tục
            try
            {
                if (context.Database.GetPendingMigrations().Any())
                {
                    context.Database.Migrate();
                }
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                // Nếu lỗi do bảng/đối tượng đã tồn tại trong database, bỏ qua và tiếp tục
                // Điều này có thể xảy ra khi database đã được tạo thủ công hoặc từ migration trước
                if (ex.Message.Contains("already an object named") || 
                    ex.Message.Contains("There is already an object named"))
                {
                    // Bỏ qua lỗi này và tiếp tục
                    // Có thể database đã được tạo từ trước
                }
                else
                {
                    // Các lỗi SQL khác sẽ được throw lại
                    throw;
                }
            }
            catch (Exception ex)
            {
                // Đối với các exception khác, chỉ log và tiếp tục nếu không phải lỗi nghiêm trọng
                // Hoặc bạn có thể throw lại nếu muốn dừng ứng dụng
                System.Diagnostics.Debug.WriteLine($"Migration warning: {ex.Message}");
            }

            if (!context.Products.Any())
            {
                context.Products.AddRange(
    // 1. Balo vải Puffy Bow nơ nền màu
    new Product
    {
        SKU = "B.110",
        Name = "Balo vải Puffy Bow nơ nền màu",
        Description = "Balo vải Puffy Bow nơ nền màu 32x38",
        Category = "Balo",
        Color = "Kem, Hồng", // Sản phẩm có 2 màu
        Dimensions = "32x38",
        Price = 260000.00m,
        
        ImageUrl = "/Home/images/PuffyBowBalo.jpg"
    },

    // 2. Hoa gấu bông lẻ hoa hồng lớn
    new Product
    {
        SKU = "H.100",
        Name = "Hoa gấu bông lẻ hoa hồng lớn",
        Description = "Hoa gấu bông lẻ hoa hồng lớn 110cm (quà tặng)",
        Category = "Quà tặng & Phụ kiện",
        Color = "Đỏ, Hồng",
        Dimensions = "110cm",
        Price = 395000.00m,
        
        ImageUrl = "/Home/images/GauBongHoa.jpg"
    },

    // 3. Khăn len Cashmere Little heart
    new Product
    {
        SKU = "K.001",
        Name = "Khăn len Cashmere Little heart kẻ ô",
        Description = "Khăn len Cashmere Little heart kẻ ô vuông nền màu tua rua 60x200",
        Category = "Phụ kiện",
        Color = "Kem, Nâu",
        Dimensions = "60x200",
        Price = 140000.00m,
        
        ImageUrl = "/Home/images/KhanLen.jpg"
    },

    // 4. Ly cốc Ghost happy
    new Product
    {
        SKU = "A.10",
        Name = "Ly cốc Ghost happy HLW kèm hộp",
        Description = "A.10 Ly cốc Ghost happy HLW kèm hộp 380ml",
        Category = "Đồ dùng nhà bếp",
        Color = "Cam, Kem",
        Dimensions = "380ml",
        Price = 140000.00m,
        
        ImageUrl = "/Home/images/CocGhost.jpg"
    },

    // 5. Hoa mộc lan bó hoa màu gà mix
    new Product
    {
        SKU = "H.200",
        Name = "Hoa mộc lan bó Hoa màu gà mix",
        Description = "Hoa mộc lan bó Hoa màu gà mix basic flower 9 bông kèm túi đen (quà tặng)",
        Category = "Hoa & Quà tặng",
        Color = "Hồng Pastel",
        Dimensions = "Mix 9 bông",
        Price = 290000.00m,
       
        ImageUrl = "/Home/images/HoaMocLan.jpg"
    },

    // 6. Hoa sáp lẻ Lan hồ điệp
    new Product
    {
        SKU = "H.201",
        Name = "Hoa sáp lẻ Lan hồ điệp Best wishes",
        Description = "Hoa sáp lẻ Lan hồ điệp Best wishes 25cm (quà tặng)",
        Category = "Hoa & Quà tặng",
        Color = "Trắng, Tím",
        Dimensions = "25cm",
        Price = 43000.00m,
       
        ImageUrl = "/Home/images/HoaSapLan.jpg"
    },

    // 7. Ô dù Cute dog
    new Product
    {
        SKU = "A.040",
        Name = "Ô dù Cute dog lông xù little things",
        Description = "A.040 Ô dù Cute dog lông xù little things 120.000đ",
        Category = "Phụ kiện",
        Color = "Kem, Hồng, Xanh",
        Dimensions = "Kich ",
        Price = 120000.00m,
       
        ImageUrl = "/Home/images/ODuCuteDog.jpg"
    },

    // === GIÁNG SINH ===
    // 8. Cây thông Noel mini
    new Product
    {
        SKU = "XM.001",
        Name = "Cây thông Noel mini trang trí",
        Description = "Cây thông Noel mini kèm đèn LED và phụ kiện trang trí",
        Category = "Giáng sinh",
        Color = "Xanh",
        Dimensions = "30cm",
        Price = 185000.00m,
        ImageUrl = "/images/xmas-tree.jpg"
    },

    // 9. Set trang trí Giáng sinh
    new Product
    {
        SKU = "XM.002", 
        Name = "Set trang trí Giáng sinh đầy đủ",
        Description = "Bộ trang trí Giáng sinh gồm quả châu, đèn led, vòng nguyệt quế",
        Category = "Giáng sinh",
        Color = "Đỏ vàng",
        Dimensions = "Set 15 món",
        Price = 320000.00m,
        ImageUrl = "/images/xmas-decoration-set.jpg"
    },

    // 10. Vòng nguyệt quế Noel
    new Product
    {
        SKU = "XM.003",
        Name = "Vòng nguyệt quế Noel cao cấp",
        Description = "Vòng nguyệt quế handmade với nơ đỏ và chuông vàng",
        Category = "Giáng sinh", 
        Color = "Xanh đỏ",
        Dimensions = "35cm",
        Price = 145000.00m,
        ImageUrl = "/images/xmas-wreath.jpg"
    },

    // === GẤU BÔNG ===
    // 11. Gấu bông teddy lớn
    new Product
    {
        SKU = "TB.001",
        Name = "Gấu bông teddy bear khổng lồ",
        Description = "Gấu bông teddy siêu mềm mại, kích thước lớn để ôm",
        Category = "Gấu bông",
        Color = "Nâu",
        Dimensions = "80cm",
        Price = 450000.00m,
        ImageUrl = "/images/teddy-bear-large.jpg"
    },

    // 12. Gấu bông unicorn
    new Product
    {
        SKU = "TB.002",
        Name = "Gấu bông unicorn đáng yêu",
        Description = "Gấu bông hình kỳ lân với sừng vàng và cánh rainbow",
        Category = "Gấu bông",
        Color = "Trắng hồng",
        Dimensions = "45cm", 
        Price = 290000.00m,
        ImageUrl = "/images/unicorn-plush.jpg"
    },

    // 13. Gấu bông couple
    new Product
    {
        SKU = "TB.003",
        Name = "Cặp gấu bông couple đôi",
        Description = "Cặp gấu bông cô dâu chú rể dành cho các cặp đôi",
        Category = "Gấu bông",
        Color = "Trắng",
        Dimensions = "30cm/cặp",
        Price = 380000.00m,
        ImageUrl = "/images/couple-bears.jpg"
    },

    // === LỊCH 2026 ===
    // 14. Lịch treo tường 2026
    new Product
    {
        SKU = "CAL.001",
        Name = "Lịch treo tường 2026 phong cảnh",
        Description = "Lịch treo tường 2026 với hình ảnh phong cảnh đẹp",
        Category = "Lịch 2026",
        Color = "Nhiều màu",
        Dimensions = "A3",
        Price = 85000.00m,
        ImageUrl = "/images/calendar-wall-2026.jpg"
    },

    // 15. Lịch để bàn 2026
    new Product
    {
        SKU = "CAL.002",
        Name = "Lịch để bàn 2026 cute animals",
        Description = "Lịch để bàn 2026 với hình ảnh động vật đáng yêu",
        Category = "Lịch 2026",
        Color = "Pastel",
        Dimensions = "15x10cm",
        Price = 55000.00m,
        ImageUrl = "/images/calendar-desk-2026.jpg"
    },

    // === TẤT VỚ ===
    // 16. Tất cotton mềm mại
    new Product
    {
        SKU = "SCK.001",
        Name = "Tất cotton mềm mại họa tiết cute",
        Description = "Tất cotton cao cấp với họa tiết động vật đáng yêu",
        Category = "Tất vớ",
        Color = "Hồng trắng",
        Dimensions = "Size 35-39",
        Price = 45000.00m,
        ImageUrl = "/images/cotton-socks-cute.jpg"
    },

    // 17. Vớ len ấm áp
    new Product
    {
        SKU = "SCK.002", 
        Name = "Vớ len ấm áp mùa đông",
        Description = "Vớ len dày dặn cho mùa đông lạnh giá",
        Category = "Tất vớ",
        Color = "Xám đen",
        Dimensions = "Size 36-42",
        Price = 65000.00m,
        ImageUrl = "/images/wool-socks-winter.jpg"
    },

    // === NẾN THƠM ===
    // 18. Nến thơm lavender
    new Product
    {
        SKU = "CDL.001",
        Name = "Nến thơm lavender thư giãn",
        Description = "Nến thơm tinh dầu lavender giúp thư giãn và ngủ ngon",
        Category = "Nến thơm",
        Color = "Tím",
        Dimensions = "200g",
        Price = 120000.00m,
        ImageUrl = "/images/lavender-candle.jpg"
    },

    // 19. Nến thơm vanilla
    new Product
    {
        SKU = "CDL.002",
        Name = "Nến thơm vanilla ngọt ngào",
        Description = "Nến thơm hương vanilla tạo không khí ấm cúng",
        Category = "Nến thơm", 
        Color = "Kem",
        Dimensions = "250g",
        Price = 135000.00m,
        ImageUrl = "/images/vanilla-candle.jpg"
    },

    // === MÔ HÌNH DIY ===
    // 20. Mô hình lắp ráp lâu đài
    new Product
    {
        SKU = "DIY.001",
        Name = "Mô hình DIY lâu đài cổ tích",
        Description = "Bộ mô hình lắp ráp lâu đài cổ tích bằng gỗ 3D",
        Category = "Mô hình DIY",
        Color = "Gỗ tự nhiên",
        Dimensions = "25x20cm",
        Price = 285000.00m,
        ImageUrl = "/images/diy-castle-model.jpg"
    },

    // 21. Mô hình máy bay DIY
    new Product
    {
        SKU = "DIY.002",
        Name = "Mô hình máy bay DIY chi tiết",
        Description = "Mô hình máy bay chi tiết có thể bay được",
        Category = "Mô hình DIY",
        Color = "Trắng xanh",
        Dimensions = "35cm",
        Price = 195000.00m,
        ImageUrl = "/images/diy-airplane-model.jpg"
    },

    // === BALO TÚI VÍ ===
    // 22. Túi xách mini pastel
    new Product
    {
        SKU = "BAG.001",
        Name = "Túi xách mini pastel đáng yêu",
        Description = "Túi xách nhỏ xinh với màu pastel dành cho bạn gái",
        Category = "Balo Túi Ví",
        Color = "Hồng pastel",
        Dimensions = "20x15cm",
        Price = 225000.00m,
        ImageUrl = "/images/mini-bag-pastel.jpg"
    },

    // 23. Ví da cao cấp
    new Product
    {
        SKU = "WAL.001",
        Name = "Ví da cao cấp nhiều ngăn",
        Description = "Ví da thật với nhiều ngăn tiện lợi cho thẻ và tiền",
        Category = "Balo Túi Ví",
        Color = "Đen nâu",
        Dimensions = "11x8cm",
        Price = 180000.00m,
        ImageUrl = "/images/leather-wallet.jpg"
    },

    // === VĂN PHÒNG PHẨM ===
    // 24. Bộ bút gel màu
    new Product
    {
        SKU = "STA.001",
        Name = "Bộ bút gel màu 12 cây",
        Description = "Bộ bút gel với 12 màu sống động cho học tập và làm việc",
        Category = "Văn phòng phẩm",
        Color = "Nhiều màu",
        Dimensions = "Set 12 cây",
        Price = 75000.00m,
        ImageUrl = "/images/gel-pen-set.jpg"
    },

    // 25. Sổ tay bullet journal
    new Product
    {
        SKU = "STA.002",
        Name = "Sổ tay bullet journal A5",
        Description = "Sổ tay bullet journal với giấy chấm bi tiện lợi",
        Category = "Văn phòng phẩm",
        Color = "Hồng mint",
        Dimensions = "A5",
        Price = 95000.00m,
        ImageUrl = "/images/bullet-journal.jpg"
    },

    // === ĐIỆN TỬ - ĐIỆN THOẠI ===
    // 26. Ốp lưng iPhone cute
    new Product
    {
        SKU = "PHN.001",
        Name = "Ốp lưng iPhone họa tiết cute bear",
        Description = "Ốp lưng iPhone silicone mềm với họa tiết gấu đáng yêu",
        Category = "Điện tử - Điện thoại",
        Color = "Hồng trắng",
        Dimensions = "iPhone 14/15",
        Price = 85000.00m,
        ImageUrl = "/images/iphone-case-bear.jpg"
    },

    // 27. Dây sạc cute
    new Product
    {
        SKU = "PHN.002",
        Name = "Dây sạc Lightning cute pastel",
        Description = "Dây sạc Lightning với vỏ bọc silicone màu pastel",
        Category = "Điện tử - Điện thoại",
        Color = "Pastel rainbow",
        Dimensions = "1m",
        Price = 65000.00m,
        ImageUrl = "/images/lightning-cable-cute.jpg"
    },

    // === GIA DỤNG ===
    // 28. Bộ chén đĩa ceramic
    new Product
    {
        SKU = "HOM.001",
        Name = "Bộ chén đĩa ceramic họa tiết hoa",
        Description = "Bộ chén đĩa 4 người với họa tiết hoa xinh xắn",
        Category = "Gia dụng",
        Color = "Trắng hoa hồng",
        Dimensions = "Bộ 16 món",
        Price = 385000.00m,
        ImageUrl = "/images/ceramic-dinnerware.jpg"
    },

    // 29. Đèn ngủ LED
    new Product
    {
        SKU = "HOM.002",
        Name = "Đèn ngủ LED hình mặt trăng",
        Description = "Đèn ngủ LED 3D hình mặt trăng có remote điều khiển",
        Category = "Gia dụng",
        Color = "Trắng vàng",
        Dimensions = "15cm",
        Price = 155000.00m,
        ImageUrl = "/images/moon-led-lamp.jpg"
    },

    // 30. Quà tặng đặc biệt - Hộp quà valentine
    new Product
    {
        SKU = "GIF.001",
        Name = "Hộp quà Valentine romantic",
        Description = "Hộp quà Valentine với chocolate và hoa hồng sáp",
        Category = "Quà tặng",
        Color = "Đỏ hồng",
        Dimensions = "25x20cm",
        Price = 295000.00m,
        ImageUrl = "/images/valentine-gift-box.jpg"
    },

    // (Giữ lại hoặc xóa các dữ liệu mẫu cũ nếu không cần thiết)
    new Product
    {
        SKU = "W001",
        Name = "Kayak",
        Description = "A boat for one person",
        Category = "Watersports",
        Price = 275m,
        Color = "Blue",
        Dimensions = "4m",
       
        ImageUrl = "/Home/images/kayak.jpg"
    }
    // ... các sản phẩm cũ khác
);

                context.SaveChanges();
            }

            // Seed Admin User nếu chưa có
            var userContext = app.ApplicationServices
                .CreateScope().ServiceProvider.GetRequiredService<DB_Entities>();

            if (!userContext.Users.Any(u => u.Role == "Admin"))
            {
                // Sử dụng phương thức GetMD5
                var adminPassword = GetMD5("admin123");
                
                var adminUser = new Users
                {
                    FirstName = "Admin",
                    LastName = "System",
                    email = "admin@moji.com",
                    password = adminPassword,
                    Role = "Admin"
                };

                userContext.Users.Add(adminUser);
                userContext.SaveChanges();
            }

            // Seed Shipping Methods
            if (!userContext.ShippingMethods.Any())
            {
                userContext.ShippingMethods.AddRange(
                    new ShippingMethod
                    {
                        Name = "Giao hàng tiêu chuẩn",
                        Description = "Giao hàng trong 3-5 ngày làm việc",
                        Cost = 30000,
                        DeliveryDays = 5,
                        IsActive = true
                    },
                    new ShippingMethod
                    {
                        Name = "Giao hàng nhanh",
                        Description = "Giao hàng trong 1-2 ngày làm việc",
                        Cost = 50000,
                        DeliveryDays = 2,
                        IsActive = true
                    }
                );
                userContext.SaveChanges();
            }

            // Seed Payment Methods
            if (!userContext.PaymentMethods.Any())
            {
                userContext.PaymentMethods.AddRange(
                    new PaymentMethod
                    {
                        Name = "Thanh toán khi nhận hàng (COD)",
                        Description = "Thanh toán bằng tiền mặt khi nhận hàng",
                        PaymentType = PaymentType.COD,
                        IsActive = true,
                        IconUrl = "/Home/images/cod.png",
                        DisplayOrder = 1
                    },
                    new PaymentMethod
                    {
                        Name = "Thanh toán thẻ ngân hàng",
                        Description = "Thanh toán bằng thẻ tín dụng hoặc thẻ ghi nợ",
                        PaymentType = PaymentType.BankCard,
                        IsActive = true,
                        IconUrl = "/Home/images/bankcard.png",
                        DisplayOrder = 2
                    },
                    new PaymentMethod
                    {
                        Name = "Ví điện tử (MoMo, ZaloPay)",
                        Description = "Thanh toán qua ví điện tử MoMo hoặc ZaloPay",
                        PaymentType = PaymentType.EWallet,
                        IsActive = true,
                        IconUrl = "/Home/images/ewallet.png",
                        DisplayOrder = 3
                    },
                    new PaymentMethod
                    {
                        Name = "Chuyển khoản ngân hàng",
                        Description = "Chuyển khoản qua ngân hàng",
                        PaymentType = PaymentType.InternetBanking,
                        IsActive = true,
                        IconUrl = "/Home/images/banking.png",
                        DisplayOrder = 4
                    },
                    new PaymentMethod
                    {
                        Name = "Thanh toán QR Code",
                        Description = "Quét mã QR để thanh toán",
                        PaymentType = PaymentType.QRCode,
                        IsActive = true,
                        IconUrl = "/Home/images/qrcode.png",
                        DisplayOrder = 5
                    }
                );
                userContext.SaveChanges();
            }
        }
    }



}
