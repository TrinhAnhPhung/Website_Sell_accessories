using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SportsStore.Filters;
using SportsStore.Models;
using SportsStore.Services.Commands;
using SportsStore.Services.Commands.Orders;
using SportsStore.Services.Interfaces;
using System;
using System.Linq;

namespace SportsStore.Controllers
{
    [AdminAuthorizationFilter]
    public class AdminController : Controller
    {
        private readonly DB_Entities _db;
        private readonly IStoreRepository _productRepository;
        private readonly ICommandDispatcher _dispatcher;

        public AdminController(DB_Entities db, IStoreRepository productRepository, ICommandDispatcher dispatcher)
        {
            _db = db;
            _productRepository = productRepository;
            _dispatcher = dispatcher;
        }

        // Dashboard: Trang tổng quan thống kê (User, Đơn hàng, Doanh thu)
        public IActionResult Dashboard()
        {
            var stats = new
            {
                TotalUsers = _db.Users.Count(),
                TotalOrders = _db.Orders.Count(),
                TotalProducts = _productRepository.Products.Count(),
                PendingOrders = _db.Orders.Count(o => o.Status == "Pending"),
                TotalRevenue = _db.Orders
                    .Where(o => o.Status == "Delivered")
                    .Sum(o => (decimal?)o.TotalAmount) ?? 0
            };

            ViewBag.Stats = stats;
            return View();
        }

        // Quản lý User: Hiển thị danh sách người dùng, tìm kiếm và lọc theo Role
        public IActionResult Users(string searchString, string roleFilter)
        {
            var users = _db.Users.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                users = users.Where(u => 
                    u.FirstName.Contains(searchString) || 
                    u.LastName.Contains(searchString) || 
                    u.email.Contains(searchString));
            }

            if (!string.IsNullOrEmpty(roleFilter) && roleFilter != "All")
            {
                users = users.Where(u => u.Role == roleFilter);
            }

            ViewBag.RoleFilter = roleFilter;
            ViewBag.SearchString = searchString;
            ViewBag.Roles = new SelectList(new[] { "All", "Admin", "User", "Manager" }, roleFilter ?? "All");

            return View(users.ToList());
        }

        // Sửa User (GET): Hiển thị form chỉnh sửa thông tin người dùng
        [HttpGet]
        public IActionResult EditUser(int id)
        {
            var user = _db.Users.Find(id);
            if (user == null)
            {
                return NotFound();
            }

            ViewBag.Roles = new SelectList(new[] { "Admin", "User", "Manager" }, user.Role);
            return View(user);
        }

        // Sửa User (POST): Xử lý cập nhật thông tin người dùng vào database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditUser(Users user)
        {
            if (ModelState.IsValid)
            {
                var existingUser = _db.Users.Find(user.idUser);
                if (existingUser == null)
                {
                    return NotFound();
                }

                existingUser.FirstName = user.FirstName;
                existingUser.LastName = user.LastName;
                existingUser.email = user.email;
                existingUser.Role = user.Role;

                // Chỉ cập nhật password nếu có giá trị mới
                if (!string.IsNullOrEmpty(user.password))
                {
                    existingUser.password = HomeController.GetMD5(user.password);
                }

                _db.SaveChanges();
                TempData["SuccessMessage"] = "Cập nhật người dùng thành công!";
                return RedirectToAction("Users");
            }

            ViewBag.Roles = new SelectList(new[] { "Admin", "User", "Manager" }, user.Role);
            return View(user);
        }

        // Xóa User: Xóa người dùng khỏi hệ thống (trừ chính mình)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteUser(int id)
        {
            var user = _db.Users.Find(id);
            if (user == null)
            {
                return NotFound();
            }

            // Kiểm tra nếu user đang là admin hiện tại
            var currentUserId = HttpContext.Session.GetInt32("idUser");
            if (user.idUser == currentUserId)
            {
                TempData["ErrorMessage"] = "Không thể xóa tài khoản của chính bạn!";
                return RedirectToAction("Users");
            }

            _db.Users.Remove(user);
            _db.SaveChanges();
            TempData["SuccessMessage"] = "Xóa người dùng thành công!";
            return RedirectToAction("Users");
        }

        // Quản lý Đơn hàng: Hiển thị danh sách đơn hàng, tìm kiếm và lọc theo trạng thái
        public IActionResult Orders(string searchString, string statusFilter)
        {
            var orders = _db.Orders
                .Include(o => o.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                orders = orders.Where(o => 
                    o.CustomerName.Contains(searchString) || 
                    o.Phone.Contains(searchString) ||
                    o.OrderID.ToString().Contains(searchString));
            }

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "All")
            {
                orders = orders.Where(o => o.Status == statusFilter);
            }

            orders = orders.OrderByDescending(o => o.OrderDate);

            ViewBag.StatusFilter = statusFilter;
            ViewBag.SearchString = searchString;
            var statusNames = Enum.GetNames(typeof(OrderStatus)).ToList();
            statusNames.Insert(0, "All");
            ViewBag.Statuses = new SelectList(statusNames, statusFilter ?? "All");

            return View(orders.ToList());
        }

        // Chi tiết Đơn hàng: Xem thông tin đầy đủ của một đơn hàng
        [HttpGet]
        public IActionResult OrderDetails(int id)
        {
            var order = _db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefault(o => o.OrderID == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // Cập nhật trạng thái Đơn hàng: Thay đổi trạng thái (Pending, Shipped, etc.)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, string status)
        {
            if (!Enum.TryParse<OrderStatus>(status, true, out var targetStatus))
            {
                TempData["ErrorMessage"] = "Trạng thái không hợp lệ.";
                return RedirectToAction("Orders");
            }

            var updatedBy = HttpContext.Session.GetString("FullName") ?? "admin";
            var command = new UpdateOrderStatusCommand(
                id,
                targetStatus,
                $"Admin set status to {targetStatus}",
                updatedBy);

            var result = await _dispatcher.SendAsync<UpdateOrderStatusCommand, CommandResult>(command);

            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Message;
            }
            else
            {
                TempData["SuccessMessage"] = "Cập nhật trạng thái đơn hàng thành công!";
            }

            return RedirectToAction("Orders");
        }

        // Xóa Đơn hàng: Xóa đơn hàng và chi tiết đơn hàng liên quan
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteOrder(int id)
        {
            var order = _db.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefault(o => o.OrderID == id);

            if (order == null)
            {
                return NotFound();
            }

            _db.OrderDetails.RemoveRange(order.OrderDetails);
            _db.Orders.Remove(order);
            _db.SaveChanges();
            TempData["SuccessMessage"] = "Xóa đơn hàng thành công!";
            return RedirectToAction("Orders");
        }

        // Quản lý Sản phẩm: Hiển thị danh sách sản phẩm, tìm kiếm và lọc theo danh mục
        public IActionResult Products(string searchString, string categoryFilter)
        {
            var products = _productRepository.Products.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                products = products.Where(p => 
                    p.Name.Contains(searchString) || 
                    p.Description.Contains(searchString) ||
                    p.SKU != null && p.SKU.Contains(searchString));
            }

            if (!string.IsNullOrEmpty(categoryFilter) && categoryFilter != "All")
            {
                products = products.Where(p => p.Category == categoryFilter);
            }

            ViewBag.CategoryFilter = categoryFilter;
            ViewBag.SearchString = searchString;
            
            // Lấy danh sách categories từ database
            var categories = _productRepository.Products
                .Select(p => p.Category)
                .Distinct()
                .ToList();
            
            var categoryList = new List<string> { "All" };
            categoryList.AddRange(categories);
            ViewBag.Categories = new SelectList(categoryList, categoryFilter ?? "All");

            return View(products.ToList());
        }

        // Thêm Sản phẩm (GET): Hiển thị form thêm mới sản phẩm
        [HttpGet]
        public IActionResult CreateProduct()
        {
            var categories = _productRepository.Products
                .Select(p => p.Category)
                .Distinct()
                .ToList();
            ViewBag.Categories = new SelectList(categories);
            return View();
        }

        // Thêm Sản phẩm (POST): Xử lý lưu sản phẩm mới vào database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateProduct(Product product)
        {
            if (ModelState.IsValid)
            {
                _productRepository.SaveProduct(product);
                TempData["SuccessMessage"] = "Thêm sản phẩm thành công!";
                return RedirectToAction("Products");
            }

            var categories = _productRepository.Products
                .Select(p => p.Category)
                .Distinct()
                .ToList();
            ViewBag.Categories = new SelectList(categories);
            return View(product);
        }

        // Sửa Sản phẩm (GET): Hiển thị form chỉnh sửa sản phẩm
        [HttpGet]
        public IActionResult EditProduct(long id)
        {
            var product = _productRepository.Products.FirstOrDefault(p => p.ProductID == id);
            if (product == null)
            {
                return NotFound();
            }

            var categories = _productRepository.Products
                .Select(p => p.Category)
                .Distinct()
                .ToList();
            ViewBag.Categories = new SelectList(categories, product.Category);
            return View(product);
        }

        // Sửa Sản phẩm (POST): Xử lý cập nhật thông tin sản phẩm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditProduct(Product product)
        {
            if (ModelState.IsValid)
            {
                _productRepository.SaveProduct(product);
                TempData["SuccessMessage"] = "Cập nhật sản phẩm thành công!";
                return RedirectToAction("Products");
            }

            var categories = _productRepository.Products
                .Select(p => p.Category)
                .Distinct()
                .ToList();
            ViewBag.Categories = new SelectList(categories, product.Category);
            return View(product);
        }

        // Xóa Sản phẩm: Xóa sản phẩm khỏi hệ thống
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteProduct(long id)
        {
            var product = _productRepository.Products.FirstOrDefault(p => p.ProductID == id);
            if (product == null)
            {
                return NotFound();
            }

            _productRepository.DeleteProduct(id);
            TempData["SuccessMessage"] = "Xóa sản phẩm thành công!";
            return RedirectToAction("Products");
        }
    }
}

