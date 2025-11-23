using Microsoft.AspNetCore.Mvc;
using SportsStore.Models.Auth;
using SportsStore.Models;
using SportsStore.Services.Interfaces;

namespace SportsStore.Controllers.Store
{
    /// <summary>
    /// Controller for user authentication and account management
    /// </summary>
    [Route("account")]
    public class AccountController : Controller
    {
        private readonly IUserService _userService;
        private readonly ICartService _cartService;

        /// <summary>
        /// Initializes a new instance of AccountController
        /// </summary>
        public AccountController(IUserService userService, ICartService cartService)
        {
            _userService = userService;
            _cartService = cartService;
        }

        /// <summary>
        /// Displays login page
        /// </summary>
        [HttpGet]
        [Route("login")]
        public IActionResult Login(string returnUrl = null)
        {
            // Redirect if already logged in
            if (IsUserLoggedIn())
            {
                return RedirectToLocal(returnUrl);
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl ?? "/" });
        }

        /// <summary>
        /// Processes user login
        /// </summary>
        [HttpPost]
        [Route("login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var result = await _userService.LoginAsync(model.Email, model.Password);
                
                if (result.success && result.user != null)
                {
                    // Set session variables
                    HttpContext.Session.SetString("UserId", result.user.idUser.ToString());
                    HttpContext.Session.SetString("UserEmail", result.user.email);
                    HttpContext.Session.SetString("UserName", $"{result.user.FirstName} {result.user.LastName}");
                    HttpContext.Session.SetString("UserRole", result.user.Role ?? "Customer");

                    // Merge cart if user has items in cart
                    var cartSessionId = HttpContext.Session.GetString("CartSessionId");
                    if (!string.IsNullOrEmpty(cartSessionId))
                    {
                        await _cartService.MergeCartsAsync(cartSessionId, result.user.idUser);
                    }

                    TempData["Success"] = "Đăng nhập thành công!";
                    return RedirectToLocal(model.ReturnUrl);
                }

                ModelState.AddModelError("", result.message);
                return View(model);
            }
            catch (Exception ex)
            {
                // Log error
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình đăng nhập");
                return View(model);
            }
        }

        /// <summary>
        /// Displays registration page
        /// </summary>
        [HttpGet]
        [Route("register")]
        public IActionResult Register()
        {
            // Redirect if already logged in
            if (IsUserLoggedIn())
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel());
        }

        /// <summary>
        /// Processes user registration
        /// </summary>
        [HttpPost]
        [Route("register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Check if email is available
                if (!await _userService.IsEmailAvailableAsync(model.Email))
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng");
                    return View(model);
                }

                // Create user entity
                var user = new Users
                {
                    email = model.Email,
                    password = model.Password, // Will be hashed in service
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Phone = model.Phone,
                    DateOfBirth = model.DateOfBirth,
                    Role = "Customer"
                };

                var result = await _userService.RegisterAsync(user);

                if (result.success)
                {
                    TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                    return RedirectToAction("Login");
                }

                ModelState.AddModelError("", result.message);
                return View(model);
            }
            catch (Exception ex)
            {
                // Log error
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình đăng ký");
                return View(model);
            }
        }

        /// <summary>
        /// Processes user logout
        /// </summary>
        [HttpPost]
        [Route("logout")]
        public IActionResult Logout()
        {
            try
            {
                // Clear session
                HttpContext.Session.Clear();
                
                TempData["Success"] = "Đăng xuất thành công!";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                // Log error
                return RedirectToAction("Index", "Home");
            }
        }

        /// <summary>
        /// Checks email availability (AJAX)
        /// </summary>
        [HttpGet]
        [Route("check-email")]
        public async Task<IActionResult> CheckEmailAvailability(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                {
                    return Json(new { available = false, message = "Email không hợp lệ" });
                }

                var isAvailable = await _userService.IsEmailAvailableAsync(email);
                
                return Json(new { 
                    available = isAvailable, 
                    message = isAvailable ? "Email có thể sử dụng" : "Email đã được sử dụng" 
                });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { available = false, message = "Có lỗi xảy ra khi kiểm tra email" });
            }
        }

        /// <summary>
        /// Displays user profile page
        /// </summary>
        [HttpGet]
        [Route("profile")]
        public async Task<IActionResult> Profile()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            try
            {
                var userId = GetCurrentUserId();
                var user = await _userService.GetUserByIdAsync(userId);

                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy thông tin người dùng";
                    return RedirectToAction("Logout");
                }

                return View(user);
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra khi tải thông tin cá nhân";
                return RedirectToAction("Index", "Home");
            }
        }

        /// <summary>
        /// Updates user profile
        /// </summary>
        [HttpPost]
        [Route("profile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(Users model)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userId = GetCurrentUserId();
                model.idUser = (int)userId;

                var result = await _userService.UpdateUserAsync(model);

                if (result)
                {
                    // Update session data
                    HttpContext.Session.SetString("UserName", $"{model.FirstName} {model.LastName}");
                    
                    TempData["Success"] = "Cập nhật thông tin thành công!";
                }
                else
                {
                    TempData["Error"] = "Có lỗi xảy ra khi cập nhật thông tin";
                }

                return View(model);
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra";
                return View(model);
            }
        }

        /// <summary>
        /// Displays change password page
        /// </summary>
        [HttpGet]
        [Route("change-password")]
        public IActionResult ChangePassword()
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            return View();
        }

        /// <summary>
        /// Processes password change
        /// </summary>
        [HttpPost]
        [Route("change-password")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (!IsUserLoggedIn())
            {
                return RedirectToAction("Login");
            }

            if (string.IsNullOrWhiteSpace(currentPassword) || 
                string.IsNullOrWhiteSpace(newPassword) || 
                newPassword != confirmPassword)
            {
                TempData["Error"] = "Thông tin mật khẩu không hợp lệ";
                return View();
            }

            try
            {
                var userId = GetCurrentUserId();
                var result = await _userService.ChangePasswordAsync(userId, currentPassword, newPassword);

                if (result)
                {
                    TempData["Success"] = "Đổi mật khẩu thành công!";
                }
                else
                {
                    TempData["Error"] = "Mật khẩu hiện tại không đúng";
                }

                return View();
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra khi đổi mật khẩu";
                return View();
            }
        }

        /// <summary>
        /// Checks if user is logged in
        /// </summary>
        private bool IsUserLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("UserId"));
        }

        /// <summary>
        /// Gets current user ID from session
        /// </summary>
        private long GetCurrentUserId()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            return long.TryParse(userIdString, out long userId) ? userId : 0;
        }

        /// <summary>
        /// Redirects to local URL or default
        /// </summary>
        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }
    }
}