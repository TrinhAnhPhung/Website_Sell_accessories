using Microsoft.AspNetCore.Mvc;
using SportsStore.Models;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http; // Cần thiết cho HttpContext.Session
using System.Linq;
using System;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic; // Added for List
using System.IO; // For Path, Directory, FileStream
using System.Text.Json;
using SportsStore.Services;
using SportsStore.Services.Interfaces;
using SportsStore.Services.Commands;
using SportsStore.Services.Commands.Orders;

namespace SportsStore.Controllers
{
    public class HomeController : Controller
    {
        // KHAI BÁO BIẾN (Chỉ đọc - readonly)
        private readonly DB_Entities _db;
        private readonly IStoreRepository repository; // ĐÃ THÊM 'readonly' CHO CẢ IStoreRepository
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILoginService _loginService; // Proxy Pattern
        private readonly IPaymentService _paymentService;
        private readonly IOrderStateService _orderStateService;
        private readonly ICommandDispatcher _dispatcher;


        // Hệ thống DI sẽ tiêm cả hai DbContext và Repository vào đây.
        public HomeController(
            DB_Entities db,
            IStoreRepository repo,
            ICloudinaryService cloudinaryService,
            ILoginService loginService,
            IPaymentService paymentService,
            IOrderStateService orderStateService,
            ICommandDispatcher dispatcher)
        {
            _db = db;
            repository = repo;
            _cloudinaryService = cloudinaryService;
            _loginService = loginService;
            _paymentService = paymentService;
            _orderStateService = orderStateService;
            _dispatcher = dispatcher;
            
            // Tạo bảng DiscountCodes nếu chưa có
            EnsureDiscountTableExists();
        }

        // Tạo bảng DiscountCodes nếu chưa có
        private void EnsureDiscountTableExists()
        {
            try
            {
                // Kiểm tra xem bảng DiscountCodes có tồn tại không
                _db.Database.ExecuteSqlRaw(@"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='DiscountCodes' AND xtype='U')
                    BEGIN
                        CREATE TABLE [dbo].[DiscountCodes] (
                            [Id] int IDENTITY(1,1) NOT NULL,
                            [Code] nvarchar(50) NOT NULL,
                            [Description] nvarchar(200) NOT NULL,
                            [DiscountType] int NOT NULL,
                            [DiscountValue] decimal(18,2) NOT NULL,
                            [MinOrderValue] decimal(18,2) NULL,
                            [MaxDiscountAmount] decimal(18,2) NULL,
                            [StartDate] datetime2 NOT NULL,
                            [EndDate] datetime2 NOT NULL,
                            [UsageLimit] int NULL,
                            [UsedCount] int NOT NULL DEFAULT 0,
                            [IsActive] bit NOT NULL DEFAULT 1,
                            [CreatedDate] datetime2 NOT NULL DEFAULT GETDATE(),
                            CONSTRAINT [PK_DiscountCodes] PRIMARY KEY CLUSTERED ([Id] ASC)
                        );
                        CREATE UNIQUE INDEX [IX_DiscountCodes_Code] ON [dbo].[DiscountCodes] ([Code]);
                    END");
                
                // Khởi tạo dữ liệu thanh toán và vận chuyển
                EnsurePaymentAndShippingData();
                
                // Thêm dữ liệu mẫu cho discount codes
                if (!_db.DiscountCodes.Any())
                {
                    var sampleCodes = new List<DiscountCode>
                    {
                        new DiscountCode
                        {
                            Code = "WELCOME10",
                            Description = "Giảm 10% cho đơn hàng đầu tiên",
                            DiscountType = DiscountType.Percentage,
                            DiscountValue = 10,
                            MinOrderValue = 100000,
                            MaxDiscountAmount = 50000,
                            StartDate = DateTime.Now,
                            EndDate = DateTime.Now.AddMonths(3),
                            UsageLimit = 100,
                            IsActive = true
                        },
                        new DiscountCode
                        {
                            Code = "SAVE20K",
                            Description = "Giảm 20,000đ cho đơn từ 200,000đ",
                            DiscountType = DiscountType.FixedAmount,
                            DiscountValue = 20000,
                            MinOrderValue = 200000,
                            StartDate = DateTime.Now,
                            EndDate = DateTime.Now.AddMonths(2),
                            UsageLimit = 50,
                            IsActive = true
                        },
                        new DiscountCode
                        {
                            Code = "FREESHIP",
                            Description = "Miễn phí vận chuyển",
                            DiscountType = DiscountType.FixedAmount,
                            DiscountValue = 30000,
                            MinOrderValue = 150000,
                            MaxDiscountAmount = 30000,
                            StartDate = DateTime.Now,
                            EndDate = DateTime.Now.AddMonths(1),
                            IsActive = true
                        },
                        new DiscountCode
                        {
                            Code = "XMAS2024",
                            Description = "Giảm 15% Giáng Sinh 2024",
                            DiscountType = DiscountType.Percentage,
                            DiscountValue = 15,
                            MinOrderValue = 300000,
                            MaxDiscountAmount = 100000,
                            StartDate = DateTime.Now,
                            EndDate = DateTime.Now.AddDays(30),
                            UsageLimit = 200,
                            IsActive = true
                        }
                    };

                    _db.DiscountCodes.AddRange(sampleCodes);
                    _db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                // Log lỗi nhưng không crash ứng dụng
                Console.WriteLine($"Error creating DiscountCodes table: {ex.Message}");
            }
        }

        // Khởi tạo dữ liệu thanh toán và vận chuyển
        private void EnsurePaymentAndShippingData()
        {
            try
            {
                // Tạo các bảng cần thiết
                CreatePaymentAndShippingTables();

                // Thêm phương thức thanh toán mặc định
                if (!_db.PaymentMethods.Any())
                {
                    var paymentMethods = new List<PaymentMethod>
                    {
                        new PaymentMethod
                        {
                            Name = "Thanh toán khi nhận hàng (COD)",
                            PaymentType = PaymentType.COD,
                            Description = "Thanh toán bằng tiền mặt khi nhận hàng",
                            IconUrl = "/images/payment/cod.png",
                            IsActive = true,
                            DisplayOrder = 1
                        },
                        new PaymentMethod
                        {
                            Name = "Thẻ ngân hàng",
                            PaymentType = PaymentType.BankCard,
                            Description = "Thanh toán bằng thẻ ATM/Credit Card",
                            IconUrl = "/images/payment/card.png",
                            FeePercentage = 2.5m,
                            IsActive = true,
                            DisplayOrder = 2
                        },
                        new PaymentMethod
                        {
                            Name = "MoMo",
                            PaymentType = PaymentType.EWallet,
                            Description = "Thanh toán qua ví MoMo",
                            IconUrl = "/images/payment/momo.png",
                            IsActive = true,
                            DisplayOrder = 3
                        },
                        new PaymentMethod
                        {
                            Name = "ZaloPay",
                            PaymentType = PaymentType.EWallet,
                            Description = "Thanh toán qua ví ZaloPay",
                            IconUrl = "/images/payment/zalopay.png",
                            IsActive = true,
                            DisplayOrder = 4
                        },
                        new PaymentMethod
                        {
                            Name = "Internet Banking",
                            PaymentType = PaymentType.InternetBanking,
                            Description = "Thanh toán qua ngân hàng trực tuyến",
                            IconUrl = "/images/payment/banking.png",
                            IsActive = true,
                            DisplayOrder = 5
                        }
                    };

                    _db.PaymentMethods.AddRange(paymentMethods);
                }

                // Thêm phương thức vận chuyển mặc định
                if (!_db.ShippingMethods.Any())
                {
                    var shippingMethods = new List<ShippingMethod>
                    {
                        new ShippingMethod
                        {
                            Name = "Giao hàng tiêu chuẩn",
                            Description = "Giao hàng trong 3-5 ngày làm việc",
                            Cost = 30000,
                            DeliveryDays = 3,
                            MaxDeliveryDays = 5,
                            FreeShippingThreshold = 500000,
                            IsActive = true,
                            DisplayOrder = 1
                        },
                        new ShippingMethod
                        {
                            Name = "Giao hàng nhanh",
                            Description = "Giao hàng trong 1-2 ngày",
                            Cost = 50000,
                            DeliveryDays = 1,
                            MaxDeliveryDays = 2,
                            IsExpress = true,
                            FreeShippingThreshold = 1000000,
                            IsActive = true,
                            DisplayOrder = 2
                        },
                        new ShippingMethod
                        {
                            Name = "Giao hàng hỏa tốc",
                            Description = "Giao hàng trong ngày (TP.HCM, Hà Nội)",
                            Cost = 100000,
                            DeliveryDays = 0,
                            MaxDeliveryDays = 1,
                            IsExpress = true,
                            IsActive = true,
                            DisplayOrder = 3
                        }
                    };

                    _db.ShippingMethods.AddRange(shippingMethods);
                }

                _db.SaveChanges();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating payment and shipping data: {ex.Message}");
            }
        }

        private void CreatePaymentAndShippingTables()
        {
            // Tạo các bảng nếu chưa có (sử dụng raw SQL để tránh migration issues)
            var sql = @"
                -- PaymentMethods table
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='PaymentMethods' AND xtype='U')
                BEGIN
                    CREATE TABLE [PaymentMethods] (
                        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        [Name] nvarchar(100) NOT NULL,
                        [PaymentType] int NOT NULL,
                        [Description] nvarchar(500),
                        [IconUrl] nvarchar(255),
                        [IsActive] bit NOT NULL DEFAULT 1,
                        [FeePercentage] decimal(5,2) NOT NULL DEFAULT 0,
                        [FixedFee] decimal(18,2) NOT NULL DEFAULT 0,
                        [DisplayOrder] int NOT NULL DEFAULT 0,
                        [CreatedDate] datetime2 NOT NULL DEFAULT GETDATE()
                    );
                END

                -- ShippingMethods table  
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='ShippingMethods' AND xtype='U')
                BEGIN
                    CREATE TABLE [ShippingMethods] (
                        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        [Name] nvarchar(100) NOT NULL,
                        [Description] nvarchar(500),
                        [Cost] decimal(18,2) NOT NULL,
                        [DeliveryDays] int NOT NULL,
                        [MaxDeliveryDays] int NOT NULL,
                        [IconUrl] nvarchar(255),
                        [IsActive] bit NOT NULL DEFAULT 1,
                        [IsExpress] bit NOT NULL DEFAULT 0,
                        [FreeShippingThreshold] decimal(18,2),
                        [DisplayOrder] int NOT NULL DEFAULT 0,
                        [CreatedDate] datetime2 NOT NULL DEFAULT GETDATE()
                    );
                END";

            _db.Database.ExecuteSqlRaw(sql);
        }

         // Trang chủ: Hiển thị danh sách sản phẩm nổi bật và trạng thái yêu thích
         public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            var favoriteIds = new List<long>();

            // Nếu người dùng đã đăng nhập, lấy danh sách ID sản phẩm yêu thích
            if (userId != null)
            {
                favoriteIds = _db.FavoriteProducts
                                 .Where(f => f.UserID == userId)
                                 .Select(f => f.ProductID)
                                 .ToList();
            }

            // Lấy sản phẩm và tạo ViewModel, gán cờ IsFavorite
            var products = repository.Products
                              .OrderByDescending(p => p.ProductID)
                              .Select(p => new SportsStore.Models.ViewModels.ProductItemViewModel
                              {
                                  ProductID = p.ProductID,
                                  SKU = p.SKU,
                                  Name = p.Name,
                                  Price = p.Price,
                                  ImageUrl = p.ImageUrl,
                                  IsFavorite = favoriteIds.Contains(p.ProductID) // Kiểm tra yêu thích
                              }).ToList();

            return View(products);
        }

         // 2. Action TOGGLEFAVORITE để xử lý bấm nút tim
        // Xử lý Ajax: Thêm hoặc xóa sản phẩm khỏi danh sách yêu thích
        [HttpPost]
        public IActionResult ToggleFavorite(long productId)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
                return Json(new { success = false, message = "Bạn cần đăng nhập để sử dụng chức năng này." });

            var fav = _db.FavoriteProducts.FirstOrDefault(f => f.UserID == userId && f.ProductID == productId);

            if (fav == null)
            {
                // Thêm vào yêu thích
                _db.FavoriteProducts.Add(new FavoriteProduct { UserID = userId.Value, ProductID = productId });
                _db.SaveChanges();
                return Json(new { success = true, message = "Đã thêm vào danh sách yêu thích!", isFavorite = true });
            }
            else
            {
                // Xóa khỏi yêu thích
                _db.FavoriteProducts.Remove(fav);
                _db.SaveChanges();
                return Json(new { success = true, message = "Đã xóa khỏi danh sách yêu thích.", isFavorite = false });
            }
        }




        // Trang Đăng ký: Hiển thị form đăng ký thành viên mới
        public ActionResult Register()
        {
            return View();
        }

        // Xử lý Đăng ký: Validate dữ liệu, mã hóa mật khẩu và tạo tài khoản
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(Users _user)
        {
            if (ModelState.IsValid)
            {
                var check = _db.Users.FirstOrDefault(s => s.email == _user.email);
                if (check == null)
                {
                    _user.password = GetMD5(_user.password);
                    // Đặt role mặc định là "User" nếu chưa có
                    if (string.IsNullOrEmpty(_user.Role))
                    {
                        _user.Role = "User";
                    }
                    // Dòng code cũ không tương thích đã được loại bỏ
                    _db.Users.Add(_user);
                    _db.SaveChanges();
                    return RedirectToAction("Index");
                }
                else
                {
                    ViewBag.error = "Email already exists";
                    return View();
                }
            }
            return View();
        }

        // Trang Đăng nhập: Hiển thị form đăng nhập
        public ActionResult Login()
        {
            return View();
        }

        // Xử lý Đăng nhập: Sử dụng Proxy Pattern để kiểm soát số lần đăng nhập thất bại
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password, bool rememberMe = false)
        {
            if (ModelState.IsValid && !string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(password))
            {
                // Gọi LoginService (Proxy) thay vì truy vấn DB trực tiếp
                var result = _loginService.Login(email, password);

                // Nếu tài khoản đang bị khóa do nhập sai nhiều lần
                if (result.IsLockedOut)
                {
                    ViewBag.error = result.Message;
                    ViewBag.isLockedOut = true;
                    ViewBag.remainingSeconds = result.RemainingSeconds;
                    return View();
                }

                if (result.Success)
                {
                    // Lưu thông tin vào Session
                    HttpContext.Session.SetString("FullName", result.FullName);
                    HttpContext.Session.SetString("Email", result.Email);
                    HttpContext.Session.SetInt32("idUser", result.UserId);
                    HttpContext.Session.SetString("Role", result.Role);

                    // Đăng nhập nhanh (Remember Me) - Lưu Cookie
                    if (rememberMe)
                    {
                        var cookieOptions = new CookieOptions
                        {
                            Expires = DateTime.Now.AddDays(30),
                            HttpOnly = true,
                            Secure = false,
                            SameSite = SameSiteMode.Lax
                        };
                        HttpContext.Response.Cookies.Append("RememberMe", result.UserId.ToString(), cookieOptions);
                    }

                    // Đảm bảo Session được lưu trước khi redirect
                    try
                    {
                        HttpContext.Session.CommitAsync().Wait();
                    }
                    catch { }

                    // Kiểm tra và chuyển hướng theo Role
                    if (string.Equals(result.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                    {
                        return RedirectToAction("Dashboard", "Admin");
                    }

                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    // Đăng nhập thất bại (chưa bị khóa)
                    ViewBag.error = result.Message;
                    ViewBag.failedAttempts = result.FailedAttempts;
                    return View();
                }
            }

            // Nếu ModelState không hợp lệ
            ViewBag.error = "Vui lòng nhập đầy đủ email và mật khẩu!";
            return View();
        }

        // Đăng xuất: Xóa Session và Cookie, quay về trang Login
        public ActionResult Logout()
        {
            // Xóa tất cả Session
            HttpContext.Session.Clear();
            
            // Xóa tất cả Cookies
            foreach (var cookie in HttpContext.Request.Cookies.Keys)
            {
                HttpContext.Response.Cookies.Delete(cookie);
            }
            
            return RedirectToAction("Login");
        }

        // Hàm tiện ích: Mã hóa chuỗi sang MD5 (dùng cho mật khẩu)
        public static string GetMD5(string str)
        {
            if (string.IsNullOrEmpty(str))
            {
                // Tránh lỗi null khi dữ liệu đầu vào không hợp lệ
                // Caller nên validate trước khi gọi hàm băm
                return string.Empty;
            }
            using (MD5 md5 = MD5.Create())
            {
                byte[] fromData = Encoding.UTF8.GetBytes(str);
                byte[] targetData = md5.ComputeHash(fromData);
                return BitConverter.ToString(targetData).Replace("-", "").ToLower();
            }
        }

        
        // Tôi chọn tên thường (Ads) để nhất quán.
        // Trang Quảng cáo/Phụ: Hiển thị sản phẩm theo danh mục (nếu có)
        public IActionResult Ads(string category = null)
        {
            IQueryable<Product> products = repository.Products;
            if (!string.IsNullOrEmpty(category))
            {
                products = products.Where(p => p.Category != null && p.Category.Contains(category));
            }
            return View(products);
        }

        // Trang Quà tặng: Hiển thị sản phẩm quà tặng với filter theo subcategory
        public IActionResult QuaTang(string subCategory = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Quà tặng"));
            
            if (!string.IsNullOrEmpty(subCategory) && subCategory != "all")
            {
                products = products.Where(p => p.Description != null && p.Description.Contains(subCategory));
            }
            
            ViewBag.CurrentSubCategory = subCategory ?? "all";
            ViewBag.SubCategories = new List<string> 
            {
                "Quà sinh nhật", "Quà Valentine", "Quà 8/3", "Quà Giáng sinh", "Quà Tết", "Quà đặc biệt"
            };
            
            return View(products.ToList());
        }

        // Trang Giáng sinh: Hiển thị sản phẩm Giáng sinh với theme đặc biệt
        public IActionResult GiangSinh(string filter = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Giáng sinh"));
            
            if (!string.IsNullOrEmpty(filter))
            {
                products = products.Where(p => p.Name != null && p.Name.Contains(filter));
            }
            
            ViewBag.CurrentFilter = filter;
            ViewBag.Filters = new List<string> 
            {
                "Mũ Noel", "Tất Noel", "Hộp quà", "Trang trí cây thông", "Đèn LED", "Quả châu"
            };
            
            return View(products.ToList());
        }

        // Trang Gấu bông: Hiển thị gấu bông với filter theo kích thước
        public IActionResult GauBong(string size = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Gấu bông"));
            
            if (!string.IsNullOrEmpty(size) && size != "all")
            {
                products = products.Where(p => p.Description != null && p.Description.Contains(size));
            }
            
            ViewBag.CurrentSize = size ?? "all";
            ViewBag.Sizes = new List<string> { "Nhỏ", "Vừa", "Lớn" };
            
            return View(products.ToList());
        }

        // Trang Lịch 2026: Hiển thị các loại lịch
        public IActionResult Lich2026(string type = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Lịch 2026"));
            
            if (!string.IsNullOrEmpty(type) && type != "all")
            {
                products = products.Where(p => p.Name != null && p.Name.Contains(type));
            }
            
            ViewBag.CurrentType = type ?? "all";
            ViewBag.Types = new List<string> { "Lịch để bàn", "Lịch treo tường", "Lịch mini", "Lịch bloc" };
            
            return View(products.ToList());
        }

        // Trang Tất vớ: Hiển thị tất vớ với filter theo giới tính và chủ đề
        public IActionResult TatVo(string gender = null, string theme = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Tất vớ"));
            
            if (!string.IsNullOrEmpty(gender) && gender != "all")
            {
                products = products.Where(p => p.Description != null && p.Description.Contains(gender));
            }
            
            if (!string.IsNullOrEmpty(theme) && theme != "all")
            {
                products = products.Where(p => p.Description != null && p.Description.Contains(theme));
            }
            
            ViewBag.CurrentGender = gender ?? "all";
            ViewBag.CurrentTheme = theme ?? "all";
            ViewBag.Genders = new List<string> { "Nam", "Nữ", "Unisex" };
            ViewBag.Themes = new List<string> { "Cute", "Tối giản", "Hoạt hình" };
            
            return View(products.ToList());
        }

        // Trang Nến thơm: Hiển thị nến thơm với filter theo mùi hương
        public IActionResult NenThom(string scent = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Nến thơm"));
            
            if (!string.IsNullOrEmpty(scent) && scent != "all")
            {
                products = products.Where(p => p.Description != null && p.Description.Contains(scent));
            }
            
            ViewBag.CurrentScent = scent ?? "all";
            ViewBag.Scents = new Dictionary<string, string>
            {
                { "Hoa", "Mùi hương nhẹ nhàng, thơm mát từ các loại hoa" },
                { "Trái cây", "Mùi hương tươi mát, ngọt ngào từ trái cây" },
                { "Gỗ", "Mùi hương ấm áp, sang trọng từ gỗ thơm" },
                { "Fresh", "Mùi hương tươi mới, sạch sẽ, dễ chịu" }
            };
            
            return View(products.ToList());
        }

        // Trang Mô hình DIY: Hiển thị các bộ mô hình tự lắp ráp
        public IActionResult MoHinhDIY(string difficulty = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Mô hình DIY"));
            
            if (!string.IsNullOrEmpty(difficulty) && difficulty != "all")
            {
                products = products.Where(p => p.Description != null && p.Description.Contains(difficulty));
            }
            
            ViewBag.CurrentDifficulty = difficulty ?? "all";
            ViewBag.Difficulties = new List<string> { "Dễ", "Trung bình", "Khó" };
            
            return View(products.ToList());
        }

        // Trang Balo Túi Ví: Hiển thị các loại balo, túi, ví
        public IActionResult BaloTuiVi(string type = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Balo Túi Ví"));
            
            if (!string.IsNullOrEmpty(type) && type != "all")
            {
                products = products.Where(p => p.Name != null && p.Name.Contains(type));
            }
            
            ViewBag.CurrentType = type ?? "all";
            ViewBag.Types = new List<string> { "Balo", "Túi xách", "Ví", "Túi đeo chéo" };
            
            return View(products.ToList());
        }

        // Trang Văn phòng phẩm: Hiển thị đồ dùng văn phòng
        public IActionResult VanPhongPham(string category = null)
        {
            IQueryable<Product> products = repository.Products
                .Where(p => p.Category != null && p.Category.Contains("Văn phòng phẩm"));
            
            if (!string.IsNullOrEmpty(category) && category != "all")
            {
                products = products.Where(p => p.Name != null && p.Name.Contains(category));
            }
            
            ViewBag.CurrentCategory = category ?? "all";
            ViewBag.Categories = new List<string> { "Bút", "Sổ tay", "Sticker", "Kẹp giấy", "Máy tính" };
            
            return View(products.ToList());
        }

        // Trang Danh sách sản phẩm: Tìm kiếm, lọc theo giá/danh mục và sắp xếp
        public IActionResult Products(string search = null, string category = null, decimal? minPrice = null, decimal? maxPrice = null, string sortBy = "Mới nhất")
        {
            IQueryable<Product> products = repository.Products;

            // Tìm kiếm theo tên, mô tả, SKU
            if (!string.IsNullOrEmpty(search))
            {
                products = products.Where(p => 
                    (p.Name != null && p.Name.Contains(search)) ||
                    (p.Description != null && p.Description.Contains(search)) ||
                    (p.SKU != null && p.SKU.Contains(search)));
            }

            // Lọc theo danh mục
            if (!string.IsNullOrEmpty(category))
            {
                products = products.Where(p => p.Category != null && p.Category.Contains(category));
            }

            // Lọc theo giá
            if (minPrice.HasValue)
            {
                products = products.Where(p => p.Price >= minPrice.Value);
            }
            if (maxPrice.HasValue)
            {
                products = products.Where(p => p.Price <= maxPrice.Value);
            }

            // Sắp xếp
            switch (sortBy)
            {
                case "Giá tăng dần":
                    products = products.OrderBy(p => p.Price);
                    break;
                case "Giá giảm dần":
                    products = products.OrderByDescending(p => p.Price);
                    break;
                case "Tên A-Z":
                    products = products.OrderBy(p => p.Name);
                    break;
                case "Tên Z-A":
                    products = products.OrderByDescending(p => p.Name);
                    break;
                case "Mới nhất":
                default:
                    products = products.OrderByDescending(p => p.ProductID);
                    break;
            }

            // Lấy danh sách categories để hiển thị trong sidebar
            var categories = repository.Products
                .Where(p => !string.IsNullOrEmpty(p.Category))
                .Select(p => p.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            // Lấy giá min và max để hiển thị trong filter
            var priceList = repository.Products
                .Where(p => p.Price > 0)
                .Select(p => p.Price)
                .ToList();

            ViewBag.Categories = categories;
            ViewBag.MinPrice = priceList.Any() ? priceList.Min() : 0;
            ViewBag.MaxPrice = priceList.Any() ? priceList.Max() : 500000;
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentCategory = category;
            ViewBag.CurrentMinPrice = minPrice;
            ViewBag.CurrentMaxPrice = maxPrice;
            ViewBag.CurrentSortBy = sortBy;

            return View(products.ToList());
        }

        // Trang Tất cả sản phẩm: Tương tự Products nhưng có thêm Phân trang (Pagination)
        public IActionResult AllProducts(string search = null, string category = null, decimal? minPrice = null, decimal? maxPrice = null, string sortBy = "Mới nhất", int page = 1, int pageSize = 12)
        {
            IQueryable<Product> products = repository.Products;

            // Tìm kiếm theo tên, mô tả, SKU
            if (!string.IsNullOrEmpty(search))
            {
                products = products.Where(p => 
                    (p.Name != null && p.Name.Contains(search)) ||
                    (p.Description != null && p.Description.Contains(search)) ||
                    (p.SKU != null && p.SKU.Contains(search)));
            }

            // Lọc theo danh mục
            if (!string.IsNullOrEmpty(category))
            {
                products = products.Where(p => p.Category != null && p.Category.Contains(category));
            }

            // Lọc theo giá
            if (minPrice.HasValue)
            {
                products = products.Where(p => p.Price >= minPrice.Value);
            }
            if (maxPrice.HasValue)
            {
                products = products.Where(p => p.Price <= maxPrice.Value);
            }

            // Sắp xếp
            switch (sortBy)
            {
                case "Giá tăng dần":
                    products = products.OrderBy(p => p.Price);
                    break;
                case "Giá giảm dần":
                    products = products.OrderByDescending(p => p.Price);
                    break;
                case "Tên A-Z":
                    products = products.OrderBy(p => p.Name);
                    break;
                case "Tên Z-A":
                    products = products.OrderByDescending(p => p.Name);
                    break;
                case "Mới nhất":
                default:
                    products = products.OrderByDescending(p => p.ProductID);
                    break;
            }

            // Phân trang
            var totalProducts = products.Count();
            var totalPages = (int)Math.Ceiling(totalProducts / (double)pageSize);
            var pagedProducts = products.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            // Lấy danh sách categories để hiển thị trong sidebar
            var categories = repository.Products
                .Where(p => !string.IsNullOrEmpty(p.Category))
                .Select(p => p.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            // Lấy giá min và max để hiển thị trong filter
            var priceList = repository.Products
                .Where(p => p.Price > 0)
                .Select(p => p.Price)
                .ToList();

            ViewBag.Categories = categories;
            ViewBag.MinPrice = priceList.Any() ? priceList.Min() : 0;
            ViewBag.MaxPrice = priceList.Any() ? priceList.Max() : 500000;
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentCategory = category;
            ViewBag.CurrentMinPrice = minPrice;
            ViewBag.CurrentMaxPrice = maxPrice;
            ViewBag.CurrentSortBy = sortBy;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalProducts = totalProducts;
            ViewBag.PageSize = pageSize;

            return View(pagedProducts);
        }

        // API Debug: Kiểm tra thông tin user và quyền Admin (dành cho dev)
        public ActionResult CheckAdminUser(string email = "admin@moji.com")
        {
            var user = _db.Users.FirstOrDefault(u => u.email == email);
            
            if (user == null)
            {
                return Json(new { 
                    exists = false, 
                    message = $"Không tìm thấy user với email: {email}" 
                });
            }

            var userRole = string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role.Trim();
            var isAdmin = string.Equals(userRole, "Admin", StringComparison.OrdinalIgnoreCase);
            
            // Kiểm tra password hash
            var passwordHash = GetMD5("admin123");

            return Json(new { 
                exists = true,
                id = user.idUser,
                email = user.email,
                firstName = user.FirstName,
                lastName = user.LastName,
                role = user.Role ?? "NULL",
                roleTrimmed = userRole,
                roleLength = user.Role?.Length ?? 0,
                isAdmin = isAdmin,
                passwordMatch = user.password == passwordHash,
                passwordInDb = user.password,
                expectedPasswordHash = passwordHash,
                roleBytes = user.Role != null ? string.Join(",", System.Text.Encoding.UTF8.GetBytes(user.Role)) : "null",
                message = isAdmin ? "User này là Admin - sẽ chuyển đến Dashboard" : "User này không phải Admin - sẽ chuyển đến Index"
            });
        }
        
        // API Debug: Test đăng nhập và kiểm tra Session (dành cho dev)
        public ActionResult TestLogin(string email, string password)
        {
            var f_password = GetMD5(password);
            // Sử dụng == thay vì .Equals() để tránh SqlNullValueException
            var user = _db.Users.FirstOrDefault(s => s.email == email && s.password == f_password);
            
            if (user == null)
            {
                return Json(new { 
                    success = false, 
                    message = "Email hoặc mật khẩu không đúng",
                    passwordHash = f_password
                });
            }

            var userRole = string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role.Trim();
            var isAdmin = string.Equals(userRole, "Admin", StringComparison.OrdinalIgnoreCase);
            
            // Test session
            HttpContext.Session.SetString("Role", userRole);
            HttpContext.Session.CommitAsync().Wait();
            var sessionRole = HttpContext.Session.GetString("Role");

            return Json(new { 
                success = true,
                user = new {
                    email = user.email,
                    role = userRole,
                    isAdmin = isAdmin
                },
                session = new {
                    role = sessionRole,
                    roleIsAdmin = string.Equals(sessionRole, "Admin", StringComparison.OrdinalIgnoreCase)
                },
                redirectUrl = isAdmin ? "/Admin/Dashboard" : "/Home/Index",
                message = isAdmin ? "Sẽ chuyển hướng đến Admin Dashboard" : "Sẽ chuyển hướng đến Home Index"
            });
        }

        // Trang Hồ sơ: Hiển thị thông tin cá nhân của user đang đăng nhập
        public IActionResult Profile()
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Kiểm tra nếu là Admin thì không cho truy cập Profile
            var role = HttpContext.Session.GetString("Role");
            if (!string.IsNullOrEmpty(role) && string.Equals(role.Trim(), "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Dashboard", "Admin");
            }

            var user = _db.Users.Find(userId);
            if (user == null)
            {
                return RedirectToAction("Login", "Home");
            }

            return View(user);
        }

        // Xử lý Hồ sơ: Cập nhật thông tin cá nhân
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Profile(Users model)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Kiểm tra nếu là Admin thì không cho truy cập Profile
            var role = HttpContext.Session.GetString("Role");
            if (!string.IsNullOrEmpty(role) && string.Equals(role.Trim(), "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Dashboard", "Admin");
            }

            var user = _db.Users.Find(userId);
            if (user == null)
            {
                return RedirectToAction("Login", "Home");
            }

            if (ModelState.IsValid)
            {
                // Cập nhật thông tin - chỉ cập nhật nếu có giá trị
                if (!string.IsNullOrEmpty(model.FirstName))
                    user.FirstName = model.FirstName;
                if (!string.IsNullOrEmpty(model.LastName))
                    user.LastName = model.LastName;
                if (model.DateOfBirth.HasValue)
                    user.DateOfBirth = model.DateOfBirth;
                if (!string.IsNullOrEmpty(model.Phone))
                    user.Phone = model.Phone;
                if (!string.IsNullOrEmpty(model.Province))
                    user.Province = model.Province;
                if (!string.IsNullOrEmpty(model.District))
                    user.District = model.District;
                if (!string.IsNullOrEmpty(model.Address))
                    user.Address = model.Address;
                if (!string.IsNullOrEmpty(model.AvatarUrl))
                    user.AvatarUrl = model.AvatarUrl;
                // Email không được thay đổi
                // Password không được thay đổi ở đây (cần action riêng)

                _db.SaveChanges();

                // Cập nhật session
                var fullName = (user.FirstName ?? "") + " " + (user.LastName ?? "");
                HttpContext.Session.SetString("FullName", fullName.Trim());

                ViewBag.Success = "Cập nhật thông tin thành công!";
            }

            return View(user);
        }

        // Xử lý Upload: Tải lên ảnh đại diện cho user
        [HttpPost]
        public async Task<IActionResult> UploadAvatar(IFormFile avatarFile)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập" });
            }

            if (avatarFile == null || avatarFile.Length == 0)
            {
                return Json(new { success = false, message = "Vui lòng chọn ảnh" });
            }

            // Kiểm tra định dạng file
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var fileExtension = Path.GetExtension(avatarFile.FileName).ToLower();
            if (!allowedExtensions.Contains(fileExtension))
            {
                return Json(new { success = false, message = "Chỉ chấp nhận file ảnh: JPG, PNG, GIF" });
            }

            // Kiểm tra kích thước (max 5MB)
            if (avatarFile.Length > 5 * 1024 * 1024)
            {
                return Json(new { success = false, message = "Kích thước ảnh không được vượt quá 5MB" });
            }

            try
            {
                // Upload lên Cloudinary
                var imageUrl = await _cloudinaryService.UploadImageAsync(avatarFile);

                // Cập nhật database
                var user = _db.Users.Find(userId);
                if (user != null)
                {
                    user.AvatarUrl = imageUrl;
                    _db.SaveChanges();
                }

                return Json(new { success = true, message = "Upload ảnh đại diện thành công", avatarUrl = imageUrl });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi upload: " + ex.Message });
            }
        }

        // Trang Quên mật khẩu: Hiển thị form nhập email
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // Xử lý Quên mật khẩu: Kiểm tra email và tạo token reset (giả lập gửi email)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                ViewBag.Error = "Vui lòng nhập email";
                return View();
            }

            var user = _db.Users.FirstOrDefault(u => u.email == email);
            if (user == null)
            {
                // Không tiết lộ email có tồn tại hay không (bảo mật)
                ViewBag.Success = "Nếu email tồn tại, chúng tôi đã gửi link đặt lại mật khẩu đến email của bạn.";
                return View();
            }

            // Tạo token reset password
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            var resetToken = token.Replace("+", "-").Replace("/", "_").Replace("=", "");

            // Lưu token vào Session (trong thực tế nên lưu vào database với thời hạn)
            HttpContext.Session.SetString($"ResetToken_{user.idUser}", resetToken);
            HttpContext.Session.SetString($"ResetToken_Email_{resetToken}", email);
            HttpContext.Session.SetString($"ResetToken_Expiry_{resetToken}", DateTime.Now.AddHours(1).ToString());

            // Tạo link reset (trong thực tế nên gửi email)
            var resetLink = Url.Action("ResetPassword", "Home", new { token = resetToken }, Request.Scheme);
            
            // TODO: Gửi email chứa resetLink
            // Trong demo, hiển thị link trực tiếp
            ViewBag.Success = $"Link đặt lại mật khẩu đã được tạo. <a href='{resetLink}'>Click vào đây để đặt lại mật khẩu</a>";
            ViewBag.ResetLink = resetLink; // Hiển thị link để test

            return View();
        }

        // Trang Đặt lại mật khẩu: Hiển thị form nhập mật khẩu mới (cần token hợp lệ)
        public IActionResult ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                ViewBag.Error = "Token không hợp lệ";
                return View();
            }

            var email = HttpContext.Session.GetString($"ResetToken_Email_{token}");
            var expiry = HttpContext.Session.GetString($"ResetToken_Expiry_{token}");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(expiry))
            {
                ViewBag.Error = "Token không hợp lệ hoặc đã hết hạn";
                return View();
            }

            if (DateTime.Parse(expiry) < DateTime.Now)
            {
                ViewBag.Error = "Token đã hết hạn. Vui lòng yêu cầu lại.";
                return View();
            }

            ViewBag.Token = token;
            ViewBag.Email = email;
            return View();
        }

        // Xử lý Đặt lại mật khẩu: Cập nhật mật khẩu mới vào database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetPassword(string token, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(newPassword))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin";
                ViewBag.Token = token;
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp";
                ViewBag.Token = token;
                return View();
            }

            if (newPassword.Length < 6)
            {
                ViewBag.Error = "Mật khẩu phải có ít nhất 6 ký tự";
                ViewBag.Token = token;
                return View();
            }

            var email = HttpContext.Session.GetString($"ResetToken_Email_{token}");
            var expiry = HttpContext.Session.GetString($"ResetToken_Expiry_{token}");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(expiry))
            {
                ViewBag.Error = "Token không hợp lệ hoặc đã hết hạn";
                return View();
            }

            if (DateTime.Parse(expiry) < DateTime.Now)
            {
                ViewBag.Error = "Token đã hết hạn. Vui lòng yêu cầu lại.";
                return View();
            }

            var user = _db.Users.FirstOrDefault(u => u.email == email);
            if (user == null)
            {
                ViewBag.Error = "Người dùng không tồn tại";
                return View();
            }

            // Cập nhật mật khẩu
            user.password = GetMD5(newPassword);
            _db.SaveChanges();

            // Xóa token
            HttpContext.Session.Remove($"ResetToken_{user.idUser}");
            HttpContext.Session.Remove($"ResetToken_Email_{token}");
            HttpContext.Session.Remove($"ResetToken_Expiry_{token}");

            ViewBag.Success = "Đặt lại mật khẩu thành công! Vui lòng đăng nhập lại.";
            return RedirectToAction("Login");
        }

        // Trang Đổi mật khẩu: Hiển thị form đổi mật khẩu cho user đã đăng nhập
      [HttpGet]
  public IActionResult ChangePassword()
  {
      var userId = HttpContext.Session.GetInt32("idUser");
      if (userId == null)
          return RedirectToAction("Login");

      var user = _db.Users.FirstOrDefault(u => u.idUser == userId);
      if (user == null) return NotFound();

      var model = new ChangePasswordViewModel
      {
          idUser = user.idUser,
          FullName = $"{user.FirstName} {user.LastName}"
      };

      return View(model);
  }

  // Xử lý Đổi mật khẩu: Kiểm tra mật khẩu cũ và cập nhật mật khẩu mới
  [HttpPost]
  [ValidateAntiForgeryToken]
  public IActionResult ChangePassword(ChangePasswordViewModel model)
  {
      var userId = HttpContext.Session.GetInt32("idUser");
      if (userId == null)
          return RedirectToAction("Login");

      var user = _db.Users.FirstOrDefault(u => u.idUser == userId);
      if (user == null) return NotFound();

      // Gán lại FullName để không bị null khi trả về view
      model.FullName = $"{user.FirstName} {user.LastName}";

      if (!ModelState.IsValid)
      {
          return View(model);
      }

      var oldHash = GetMD5(model.OldPassword);
      if (user.password != oldHash)
      {
          ModelState.AddModelError("", "Mật khẩu cũ không đúng!");
          return View(model);
      }

      user.password = GetMD5(model.NewPassword);
      _db.SaveChanges();

      TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
      return RedirectToAction("ChangePassword");
  }







  // Trang Yêu thích: Hiển thị danh sách sản phẩm user đã like
  [HttpGet]
  public IActionResult Favorites()
  {
      var userId = HttpContext.Session.GetInt32("idUser");
      if (userId == null)
          return RedirectToAction("Login");

      var favoriteProducts = _db.FavoriteProducts
          .Where(f => f.UserID == userId)
          .Join(_db.Products,
                f => f.ProductID,
                p => p.ProductID,
                (f, p) => new FavoriteProductViewModel
                {
                    ProductID = p.ProductID,
                    Name = p.Name,
                    Price = p.Price,
                    ImageUrl = p.ImageUrl,
                }).ToList();

      ViewBag.FullName = HttpContext.Session.GetString("FullName") ?? "";

      return View(favoriteProducts);
  }

  // Xử lý Xóa yêu thích: Xóa sản phẩm khỏi danh sách yêu thích từ trang Favorites
  [HttpPost]
  public IActionResult RemoveFavorite(long productId)
  {
      var userId = HttpContext.Session.GetInt32("idUser");
      if (userId == null)
          return RedirectToAction("Login");

      var favorite = _db.FavoriteProducts.FirstOrDefault(f => f.UserID == userId && f.ProductID == productId);
      if (favorite != null)
      {
          _db.FavoriteProducts.Remove(favorite);
          _db.SaveChanges();
          TempData["SuccessMessage"] = "Đã xóa sản phẩm khỏi yêu thích!";
      }
      else
      {
          TempData["ErrorMessage"] = "Không tìm thấy sản phẩm yêu thích này.";
      }

      return RedirectToAction("Favorites");
  }


        // Trang Lịch sử đơn hàng: Hiển thị danh sách đơn hàng của user
        public IActionResult OrderHistory()
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var orders = _db.Orders
                .Where(o => o.UserID == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }

        // Chi tiết đơn hàng
        // Trang Chi tiết đơn hàng: Xem thông tin chi tiết của một đơn hàng cụ thể
        public IActionResult OrderDetail(int orderId)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var order = _db.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.OrderID == orderId && o.UserID == userId);

            if (order == null)
            {
                return RedirectToAction("OrderHistory");
            }

            return View(order);
        }

        // Xem chi tiết sản phẩm
        // Trang Chi tiết sản phẩm: Hiển thị thông tin sản phẩm và các sản phẩm liên quan
        public IActionResult ProductDetail(long id)
        {
            var product = repository.Products.FirstOrDefault(p => p.ProductID == id);
            if (product == null)
            {
                return NotFound();
            }

            // Lấy các sản phẩm cùng danh mục (gợi ý)
            var relatedProducts = repository.Products
                .Where(p => p.Category == product.Category && p.ProductID != id)
                .Take(4)
                .ToList();

            ViewBag.RelatedProducts = relatedProducts;
            return View(product);
        }

        // API Giỏ hàng: Thêm sản phẩm vào giỏ hàng (AJAX)
        [HttpPost]
        public IActionResult AddToCart(long productId, int quantity = 1)
        {
            var product = repository.Products.FirstOrDefault(p => p.ProductID == productId);
            if (product == null)
            {
                return Json(new { success = false, message = "Sản phẩm không tồn tại" });
            }

            if (quantity <= 0)
            {
                quantity = 1;
            }

            Models.Cart.AddToCart(HttpContext, product, quantity);
            var cartCount = Models.Cart.GetCartCount(HttpContext);

            return Json(new { success = true, message = "Đã thêm vào giỏ hàng", cartCount = cartCount });
        }

        // Trang Giỏ hàng: Hiển thị các sản phẩm trong giỏ
        public IActionResult Cart()
        {
            var cart = Models.Cart.GetCart(HttpContext);
            ViewBag.CartTotal = Models.Cart.GetCartTotal(HttpContext);
            return View(cart);
        }

        // API Giỏ hàng: Cập nhật số lượng sản phẩm (AJAX)
        [HttpPost]
        public IActionResult UpdateCart(long productId, int quantity)
        {
            Models.Cart.UpdateCartItem(HttpContext, productId, quantity);
            var cart = Models.Cart.GetCart(HttpContext);
            var item = cart.FirstOrDefault(c => c.ProductID == productId);

            if (item != null)
            {
                return Json(new
                {
                    success = true,
                    quantity = item.Quantity,
                    subTotal = item.SubTotal,
                    cartTotal = Models.Cart.GetCartTotal(HttpContext),
                    cartCount = Models.Cart.GetCartCount(HttpContext)
                });
            }

            return Json(new
            {
                success = true,
                removed = true,
                cartTotal = Models.Cart.GetCartTotal(HttpContext),
                cartCount = Models.Cart.GetCartCount(HttpContext)
            });
        }

        // API Giỏ hàng: Xóa sản phẩm khỏi giỏ (AJAX)
        [HttpPost]
        public IActionResult RemoveFromCart(long productId)
        {
            Models.Cart.RemoveFromCart(HttpContext, productId);
            return Json(new
            {
                success = true,
                cartTotal = Models.Cart.GetCartTotal(HttpContext),
                cartCount = Models.Cart.GetCartCount(HttpContext)
            });
        }

        // Trang Thanh toán: Hiển thị form thông tin giao hàng
        public IActionResult Checkout()
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login", "Home");
            }

            var cart = Models.Cart.GetCart(HttpContext);
            if (cart == null || !cart.Any())
            {
                return RedirectToAction("Cart", "Home");
            }

            var user = _db.Users.Find(userId);
            ViewBag.Cart = cart;
            ViewBag.CartTotal = Models.Cart.GetCartTotal(HttpContext);
            ViewBag.User = user;

            return View();
        }

        // Xử lý Đặt hàng: Tạo đơn hàng mới và lưu vào database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(int? selectedAddressId, int? selectedPaymentId, string orderNotes, string customerName, string address, string phone, string paymentData)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login", "Home");
            }

            var user = _db.Users.Find(userId);
            DeliveryAddress deliveryAddress = null;

            // Ưu tiên địa chỉ được chọn từ giao diện
            if (selectedAddressId.HasValue)
            {
                deliveryAddress = _db.DeliveryAddresses
                    .FirstOrDefault(da => da.Id == selectedAddressId.Value && da.UserId == userId.Value);
            }

            // Nếu không tìm thấy (hoặc chưa chọn), lấy địa chỉ mặc định gần nhất
            if (deliveryAddress == null)
            {
                deliveryAddress = _db.DeliveryAddresses
                    .Where(da => da.UserId == userId.Value)
                    .OrderByDescending(da => da.IsDefault)
                    .ThenByDescending(da => da.CreatedDate)
                    .FirstOrDefault();
            }

            // Điền thông tin liên hệ từ địa chỉ đã chọn / mặc định
            if (deliveryAddress != null)
            {
                customerName = string.IsNullOrWhiteSpace(customerName) ? deliveryAddress.RecipientName : customerName;
                address = string.IsNullOrWhiteSpace(address) ? deliveryAddress.GetDisplayAddress() : address;
                phone = string.IsNullOrWhiteSpace(phone) ? deliveryAddress.PhoneNumber : phone;
            }

            // Fallback: dùng thông tin hồ sơ người dùng nếu vẫn thiếu
            if (user != null)
            {
                if (string.IsNullOrWhiteSpace(customerName))
                {
                    var fullName = user.FullName();
                    if (!string.IsNullOrWhiteSpace(fullName))
                    {
                        customerName = fullName;
                    }
                }

                if (string.IsNullOrWhiteSpace(phone) && !string.IsNullOrWhiteSpace(user.Phone))
                {
                    phone = user.Phone;
                }

                if (string.IsNullOrWhiteSpace(address) && !string.IsNullOrWhiteSpace(user.Address))
                {
                    address = user.Address;
                }
            }

            var cart = Models.Cart.GetCart(HttpContext);
            if (cart == null || !cart.Any())
            {
                return RedirectToAction("Cart", "Home");
            }

            if (string.IsNullOrEmpty(customerName) || string.IsNullOrEmpty(address) || string.IsNullOrEmpty(phone))
            {
                ViewBag.Error = "Vui lòng chọn địa chỉ giao hàng hoặc cập nhật thông tin liên hệ.";
                ViewBag.Cart = cart;
                ViewBag.CartTotal = Models.Cart.GetCartTotal(HttpContext);
                ViewBag.User = user;
                return View("Checkout");
            }

            if (!selectedPaymentId.HasValue || selectedPaymentId.Value <= 0)
            {
                ViewBag.Error = "Vui lòng chọn phương thức thanh toán.";
                ViewBag.Cart = cart;
                ViewBag.CartTotal = Models.Cart.GetCartTotal(HttpContext);
                ViewBag.User = user;
                return View("Checkout");
            }

            try
            {
                var paymentMethod = _db.PaymentMethods.FirstOrDefault(pm => pm.Id == selectedPaymentId.Value && pm.IsActive);
                if (paymentMethod == null)
                {
                    ViewBag.Error = "Phương thức thanh toán không hợp lệ.";
                    ViewBag.Cart = cart;
                    ViewBag.CartTotal = Models.Cart.GetCartTotal(HttpContext);
                    ViewBag.User = user;
                    return View("Checkout");
                }

                var order = new Order
                {
                    UserID = userId.Value,
                    CustomerName = customerName,
                    Address = address,
                    Phone = phone,
                    Notes = orderNotes ?? "",
                    OrderDate = DateTime.Now,
                    TotalAmount = Models.Cart.GetCartTotal(HttpContext),
                    Status = "Pending"
                };

                _db.Orders.Add(order);
                _db.SaveChanges();

                // Thêm chi tiết đơn hàng
                foreach (var item in cart)
                {
                    var orderDetail = new OrderDetail
                    {
                        OrderID = order.OrderID,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        UnitPrice = item.Price,
                        SubTotal = item.SubTotal
                    };
                    _db.OrderDetails.Add(orderDetail);
                }

                _db.SaveChanges();
                await _orderStateService.ChangeStatusAsync(
                    order,
                    OrderStatus.Pending,
                    "Order created",
                    user?.FullName() ?? customerName ?? "customer");

                // Xóa giỏ hàng sau khi đặt hàng thành công
                Models.Cart.ClearCart(HttpContext);

                // Gọi Payment Service + Factory để xử lý đúng processor
                var paymentDataDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(paymentData))
                {
                    try
                    {
                        paymentDataDict = JsonSerializer.Deserialize<Dictionary<string, string>>(paymentData) 
                                          ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    }
                    catch { /* Ignore malformed JSON */ }
                }

                paymentDataDict.TryGetValue("cardNumber", out var cardNumber);
                paymentDataDict.TryGetValue("cardholderName", out var cardholderName);
                paymentDataDict.TryGetValue("expiryMonth", out var expiryMonth);
                paymentDataDict.TryGetValue("expiryYear", out var expiryYear);
                paymentDataDict.TryGetValue("cvv", out var cvv);

                var paymentRequest = new PaymentRequest
                {
                    OrderId = order.OrderID,
                    PaymentMethodId = paymentMethod.Id,
                    Amount = order.TotalAmount,
                    Currency = "VND",
                    UserId = userId.Value,
                    ReturnUrl = Url.Action("OrderSuccess", "Home", new { orderId = order.OrderID }, Request.Scheme),
                    Description = orderNotes,
                    CardNumber = cardNumber,
                    CardholderName = cardholderName,
                    ExpiryMonth = expiryMonth,
                    ExpiryYear = expiryYear,
                    CVV = cvv
                };

                var paymentResult = await _paymentService.ProcessPaymentAsync(paymentRequest);

                // Cập nhật trạng thái đơn theo kết quả thanh toán
                if (paymentResult != null)
                {
                    var targetStatus = MapPaymentToOrderStatus(paymentResult);
                    await _orderStateService.ChangeStatusAsync(
                        order,
                        targetStatus,
                        $"Payment status: {paymentResult.PaymentStatus ?? "Pending"}",
                        user?.FullName() ?? "system");
                }

                // Điều hướng theo loại payment
                switch (paymentMethod.PaymentType)
                {
                    case PaymentType.COD:
                    case PaymentType.BankCard:
                        // BankCard mock xử lý tại backend (90% thành công). Hiển thị trang thành công/ thất bại.
                        if (!paymentResult.Success)
                        {
                            TempData["PaymentError"] = paymentResult.Message;
                            return RedirectToAction("OrderTracking", new { orderId = order.OrderID });
                        }
                        return RedirectToAction("OrderSuccess", new { orderId = order.OrderID });

                    case PaymentType.QRCode:
                        return RedirectToAction("PayWithQr", new { orderId = order.OrderID });

                    case PaymentType.EWallet:
                    case PaymentType.InternetBanking:
                        if (!string.IsNullOrWhiteSpace(paymentResult.RedirectUrl))
                        {
                            return Redirect(paymentResult.RedirectUrl);
                        }
                        // Fallback nếu chưa có redirect cụ thể
                        return RedirectToAction("OrderTracking", new { orderId = order.OrderID });

                    default:
                        return RedirectToAction("OrderTracking", new { orderId = order.OrderID });
                }
            }
            catch (Exception ex)
            {
                var fullMessage = BuildFullExceptionMessage(ex);
                ViewBag.Error = "Có lỗi xảy ra khi đặt hàng: " + fullMessage;
                ViewBag.Cart = cart;
                ViewBag.CartTotal = Models.Cart.GetCartTotal(HttpContext);
                ViewBag.User = user;
                return View("Checkout");
            }
        }

        // Hàm tiện ích: Lấy chi tiết lỗi (Exception)
        private string BuildFullExceptionMessage(Exception ex)
        {
            if (ex == null)
            {
                return string.Empty;
            }

            var messages = new List<string>();
            var current = ex;
            while (current != null)
            {
                if (!string.IsNullOrWhiteSpace(current.Message))
                {
                    messages.Add(current.Message);
                }
                current = current.InnerException;
            }

            return string.Join(" | ", messages);
        }

        private OrderStatus MapPaymentToOrderStatus(PaymentResult paymentResult)
        {
            if (paymentResult == null)
            {
                return OrderStatus.Pending;
            }

            if (string.Equals(paymentResult.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
            {
                return OrderStatus.Confirmed;
            }

            if (string.Equals(paymentResult.PaymentStatus, "Failed", StringComparison.OrdinalIgnoreCase))
            {
                return OrderStatus.Cancelled;
            }

            return OrderStatus.Pending;
        }

        // Trang Thanh toán QR: Hiển thị mã QR để chuyển khoản
        public IActionResult PayWithQr(int orderId)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null) return RedirectToAction("Login", "Home");

            var order = _db.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.OrderID == orderId && o.UserID == userId.Value);
            if (order == null) return NotFound();

            // Lưu tạm thông tin cần thiết cho QR (ví dụ VietQR/Gpay ...)
            ViewBag.Amount = order.TotalAmount;
            ViewBag.OrderCode = $"MOJI-{order.OrderID}";
            ViewBag.QrText = $"ORDER:{order.OrderID}|AMOUNT:{order.TotalAmount}|CUST:{order.CustomerName}|PHONE:{order.Phone}";

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int orderId)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null) return RedirectToAction("Login", "Home");

            var order = _db.Orders.FirstOrDefault(o => o.OrderID == orderId && o.UserID == userId.Value);
            if (order == null) return NotFound();

            var result = await _orderStateService.ChangeStatusAsync(
                order,
                OrderStatus.Processing,
                "Payment confirmed manually",
                order.CustomerName);

            if (!result.Success)
            {
                TempData["PaymentError"] = result.Message;
            }

            return RedirectToAction("ShippingStatus", new { orderId = orderId });
        }

        // Trang Trạng thái giao hàng: Theo dõi trạng thái đơn hàng
        public IActionResult ShippingStatus(int orderId)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null) return RedirectToAction("Login", "Home");

            var order = _db.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.OrderID == orderId && o.UserID == userId.Value);
            if (order == null) return NotFound();

            return View(order);
        }

        // Hủy đơn (user chỉ được hủy trước khi shop giao hàng)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int orderId, string reason = "")
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null) return RedirectToAction("Login", "Home");

            var order = _db.Orders.FirstOrDefault(o => o.OrderID == orderId && o.UserID == userId.Value);
            if (order == null) return RedirectToAction("OrderHistory");

            // Chỉ cho hủy nếu chưa giao cho đơn vị vận chuyển
            if (!Enum.TryParse<OrderStatus>(order.Status, true, out var currentStatus))
            {
                currentStatus = OrderStatus.Pending;
            }

            var lockedStatuses = new[]
            {
                OrderStatus.Shipped,
                OrderStatus.InTransit,
                OrderStatus.OutForDelivery,
                OrderStatus.Delivered,
                OrderStatus.Returned,
                OrderStatus.Refunded
            };

            if (lockedStatuses.Contains(currentStatus))
            {
                TempData["ErrorMessage"] = "Đơn đã được gửi/đang giao, không thể hủy.";
                return RedirectToAction("OrderTracking", new { orderId });
            }

            var fullName = _db.Users.Find(userId.Value)?.FullName() ?? "user";
            var cmd = new CancelOrderCommand(
                orderId,
                string.IsNullOrWhiteSpace(reason) ? "Người dùng yêu cầu hủy trước khi giao" : reason,
                fullName);

            var result = await _dispatcher.SendAsync<CancelOrderCommand, CommandResult>(cmd);

            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction("OrderTracking", new { orderId });
            }

            TempData["SuccessMessage"] = "Đã hủy đơn hàng.";
            return RedirectToAction("OrderHistory");
        }

        // Trang Đặt hàng thành công: Thông báo kết quả
        public IActionResult OrderSuccess(int orderId)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login", "Home");
            }

            var order = _db.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.OrderID == orderId && o.UserID == userId.Value);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // Quản lý và hiển thị: Trang điện tử - điện thoại với filter theo loại phụ kiện
        public IActionResult DienTuDienThoai(string accessoryType = "all")
        {
            ViewBag.Title = "Điện tử - Điện thoại";
            
            // Danh sách các loại phụ kiện điện thoại
            var accessoryTypes = new List<string> { "Ốp lưng", "Dán màn hình", "Sạc dự phòng", "Cáp sạc", "Tai nghe", "Giá đỡ" };
            ViewBag.AccessoryTypes = accessoryTypes;
            ViewBag.CurrentAccessoryType = accessoryType;

            // Lọc sản phẩm theo category "Điện tử - Điện thoại"
            var products = _db.Products.Where(p => p.Category == "Điện tử - Điện thoại").ToList();

            // Nếu có filter theo loại phụ kiện
            if (accessoryType != "all" && accessoryTypes.Contains(accessoryType))
            {
                products = products.Where(p => p.Name.Contains(accessoryType) || 
                                             p.Description.Contains(accessoryType)).ToList();
            }

            return View(products);
        }

        // Quản lý và hiển thị: Trang gia dụng với filter theo phòng
        public IActionResult GiaDung(string room = "all")
        {
            ViewBag.Title = "Gia dụng";
            
            // Danh sách các phòng
            var rooms = new List<string> { "Phòng bếp", "Phòng ngủ", "Phòng khách", "Phòng tắm" };
            ViewBag.Rooms = rooms;
            ViewBag.CurrentRoom = room;

            // Lọc sản phẩm theo category "Gia dụng"
            var products = _db.Products.Where(p => p.Category == "Gia dụng").ToList();

            // Nếu có filter theo phòng
            if (room != "all" && rooms.Contains(room))
            {
                products = products.Where(p => p.Name.Contains(room) || 
                                             p.Description.Contains(room)).ToList();
            }

            return View(products);
        }

        // Chức năng áp dụng mã giảm giá
        [HttpPost]
        public IActionResult ApplyDiscountCode(string discountCode)
        {
            if (string.IsNullOrEmpty(discountCode))
            {
                return Json(new { success = false, message = "Vui lòng nhập mã giảm giá" });
            }

            // Tìm mã giảm giá trong database
            var discount = _db.DiscountCodes.FirstOrDefault(d => 
                d.Code.ToUpper() == discountCode.ToUpper() && d.IsActive);

            if (discount == null)
            {
                return Json(new { success = false, message = "Mã giảm giá không tồn tại" });
            }

            if (!discount.IsValid())
            {
                return Json(new { success = false, message = "Mã giảm giá đã hết hạn hoặc đã hết lượt sử dụng" });
            }

            // Tính toán giảm giá
            var cartTotal = Models.Cart.GetCartTotal(HttpContext);
            var discountAmount = discount.CalculateDiscount(cartTotal);

            if (discountAmount == 0)
            {
                var minOrderMsg = discount.MinOrderValue.HasValue 
                    ? $"Đơn hàng tối thiểu {discount.MinOrderValue:N0}₫" 
                    : "Không đủ điều kiện áp dụng";
                return Json(new { success = false, message = minOrderMsg });
            }

            // Áp dụng mã giảm giá
            Models.Cart.ApplyDiscountCode(HttpContext, discount.Code, discountAmount);

            return Json(new 
            { 
                success = true, 
                message = "Áp dụng mã giảm giá thành công",
                discountAmount = discountAmount,
                discountCode = discount.Code,
                finalTotal = Models.Cart.GetFinalTotal(HttpContext)
            });
        }

        // Xóa mã giảm giá
        [HttpPost]
        public IActionResult RemoveDiscountCode()
        {
            Models.Cart.ClearDiscountCode(HttpContext);
            return Json(new 
            { 
                success = true, 
                message = "Đã xóa mã giảm giá",
                finalTotal = Models.Cart.GetFinalTotal(HttpContext)
            });
        }

        // Lưu giỏ hàng khi thoát
        [HttpPost]
        public IActionResult SaveCartOnExit()
        {
            Models.Cart.SaveCartToStorage(HttpContext);
            return Json(new { success = true });
        }

        // Load giỏ hàng khi vào trang
        public IActionResult LoadSavedCart()
        {
            Models.Cart.LoadCartFromStorage(HttpContext);
            return Json(new 
            { 
                success = true, 
                cartCount = Models.Cart.GetCartCount(HttpContext),
                cartTotal = Models.Cart.GetCartTotal(HttpContext),
                discountCode = Models.Cart.GetDiscountCode(HttpContext),
                discountAmount = Models.Cart.GetDiscountAmount(HttpContext),
                finalTotal = Models.Cart.GetFinalTotal(HttpContext)
            });
        }

        // API endpoints cho checkout
        [HttpGet]
        public async Task<IActionResult> GetUserAddresses()
        {
            try
            {
                var userId = HttpContext.Session.GetInt32("idUser");
                if (userId == null)
                {
                    return Json(new List<object>());
                }

                var addresses = await _db.DeliveryAddresses
                    .Where(a => a.UserId == userId && a.IsActive)
                    .OrderByDescending(a => a.IsDefault)
                    .ThenByDescending(a => a.CreatedDate)
                    .Select(a => new
                    {
                        id = a.Id,
                        name = a.RecipientName, // Dùng RecipientName làm name
                        recipientName = a.RecipientName,
                        recipientPhone = a.PhoneNumber,
                        fullAddress = a.FullAddress,
                        isDefault = a.IsDefault,
                        latitude = a.Latitude,
                        longitude = a.Longitude
                    })
                    .ToListAsync();

                return Json(addresses);
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new List<object>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetShippingMethods()
        {
            try
            {
                var methods = await _db.ShippingMethods
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Cost)
                    .Select(s => new
                    {
                        id = s.Id,
                        name = s.Name,
                        description = s.Description,
                        baseFee = s.Cost,
                        estimatedDays = s.DeliveryDays,
                        freeShippingThreshold = s.FreeShippingThreshold
                    })
                    .ToListAsync();

                return Json(methods);
            }
            catch (Exception ex)
            {
                return Json(new List<object>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetPaymentMethods()
        {
            try
            {
                var methods = await _db.PaymentMethods
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.FixedFee)
                    .Select(p => new
                    {
                        id = p.Id,
                        name = p.Name,
                        description = p.Description,
                        type = p.PaymentType.ToString(),
                        fee = p.FixedFee,
                        isDefault = false // Tạm thời set false, có thể thêm property IsDefault sau
                    })
                    .ToListAsync();

                return Json(methods);
            }
            catch (Exception ex)
            {
                return Json(new List<object>());
            }
        }

        // Helper method to get current user ID
        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("idUser");
        }

        // Helper method to get cart items from session
        private async Task<List<CartItem>> GetCartItemsFromSession()
        {
            var cart = Models.Cart.GetCart(HttpContext);
            if (cart == null || !cart.Any())
                return new List<CartItem>();

            var cartItems = new List<CartItem>();
            foreach (var item in cart)
            {
                var product = await _db.Products.FindAsync(item.ProductID);
                if (product != null)
                {
                    cartItems.Add(new CartItem
                    {
                        ProductID = item.ProductID,
                        Name = product.Name,
                        Price = product.Price,
                        ImageUrl = product.ImageUrl,
                        Quantity = item.Quantity,
                        SKU = product.SKU ?? ""
                    });
                }
            }
            return cartItems;
        }

        // DTO cho save address request
        public class SaveAddressRequest
        {
            public string Name { get; set; }
            public string RecipientName { get; set; }
            public string RecipientPhone { get; set; }
            public string FullAddress { get; set; }
            public string Province { get; set; }
            public string District { get; set; }
            public string Ward { get; set; }
            public string StreetAddress { get; set; }
            public bool IsDefault { get; set; }
            public decimal? Latitude { get; set; }
            public decimal? Longitude { get; set; }
        }

        // DTO cho place order request
        public class PlaceOrderRequest
        {
            public int SelectedAddressId { get; set; }
            public int SelectedShippingId { get; set; }
            public int SelectedPaymentId { get; set; }
            public string OrderNotes { get; set; }
            public string PaymentData { get; set; }
            public string AppliedCoupons { get; set; }
        }

        // Order tracking action
        public IActionResult OrderTracking(int orderId)
        {
            var userId = HttpContext.Session.GetInt32("idUser");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var order = _db.Orders.FirstOrDefault(o => o.OrderID == orderId && o.UserID == userId.Value);
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // Address API endpoints
        [HttpGet]
        public async Task<IActionResult> GetProvinces()
        {
            try
            {
                var addressService = HttpContext.RequestServices.GetRequiredService<IAddressService>();
                var provinces = await addressService.GetProvincesAsync();
                return Json(new { success = true, data = provinces });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetDistricts(string provinceId)
        {
            try
            {
                var addressService = HttpContext.RequestServices.GetRequiredService<IAddressService>();
                if (int.TryParse(provinceId, out int provinceIdInt))
                {
                    var districts = await addressService.GetDistrictsAsync(provinceIdInt);
                    return Json(new { success = true, data = districts });
                }
                return Json(new { success = false, message = "Invalid province ID" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetWards(string districtId)
        {
            try
            {
                var addressService = HttpContext.RequestServices.GetRequiredService<IAddressService>();
                if (int.TryParse(districtId, out int districtIdInt))
                {
                    var wards = await addressService.GetWardsAsync(districtIdInt);
                    return Json(new { success = true, data = wards });
                }
                return Json(new { success = false, message = "Invalid district ID" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveAddress()
        {
            try
            {
                var addressName = Request.Form["addressName"];
                var recipientName = Request.Form["recipientName"];
                var recipientPhone = Request.Form["recipientPhone"];
                var provinceCode = Request.Form["provinceSelect"];
                var districtCode = Request.Form["districtSelect"];
                var wardCode = Request.Form["wardSelect"];
                var streetAddress = Request.Form["streetAddress"];
                var isDefault = Request.Form["isDefault"] == "on";
                var latitude = double.TryParse(Request.Form["latitude"], out var lat) ? lat : 0;
                var longitude = double.TryParse(Request.Form["longitude"], out var lng) ? lng : 0;

                var userId = GetCurrentUserId();
                if (!userId.HasValue || userId.Value <= 0)
                {
                    return Json(new { success = false, message = "User not logged in" });
                }

                // Tạo full address
                var addressService = HttpContext.RequestServices.GetRequiredService<IAddressService>();
                var provinces = await addressService.GetProvincesAsync();
                
                // Convert string to int
                var provinceCodeInt = int.TryParse(provinceCode, out var pCode) ? pCode : 0;
                var districtCodeInt = int.TryParse(districtCode, out var dCode) ? dCode : 0;
                var wardCodeInt = int.TryParse(wardCode, out var wCode) ? wCode : 0;
                
                var districts = await addressService.GetDistrictsAsync(provinceCodeInt);
                var wards = await addressService.GetWardsAsync(districtCodeInt);

                var provinceName = provinces.FirstOrDefault(p => p.Code == provinceCodeInt)?.Name ?? "";
                var districtName = districts.FirstOrDefault(d => d.Code == districtCodeInt)?.Name ?? "";
                var wardName = wards.FirstOrDefault(w => w.Code == wardCodeInt)?.Name ?? "";

                var fullAddress = $"{streetAddress}, {wardName}, {districtName}, {provinceName}".Trim(',', ' ');

                var deliveryAddress = new DeliveryAddress
                {
                    UserId = userId.Value,
                    RecipientName = recipientName,
                    PhoneNumber = recipientPhone,
                    FullAddress = fullAddress,
                    Province = provinceName,
                    District = districtName,
                    Ward = wardName,
                    Latitude = latitude != 0 ? (decimal?)latitude : null,
                    Longitude = longitude != 0 ? (decimal?)longitude : null,
                    IsDefault = isDefault,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                };

                // Nếu là default, bỏ default của các address khác
                if (isDefault)
                {
                    var existingDefaults = await _db.DeliveryAddresses
                        .Where(da => da.UserId == userId.Value && da.IsDefault)
                        .ToListAsync();
                    
                    foreach (var addr in existingDefaults)
                    {
                        addr.IsDefault = false;
                    }
                }

                _db.DeliveryAddresses.Add(deliveryAddress);
                await _db.SaveChangesAsync();

                return Json(new { success = true, message = "Address saved successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}

// Model cho OrderItem
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public Order Order { get; set; }
    public Product Product { get; set; }
}


