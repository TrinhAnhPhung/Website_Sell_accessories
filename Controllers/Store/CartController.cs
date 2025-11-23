using Microsoft.AspNetCore.Mvc;
using SportsStore.Services.Interfaces;

namespace SportsStore.Controllers.Store
{
    /// <summary>
    /// Controller for shopping cart operations
    /// </summary>
    [Route("cart")]
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IProductService _productService;

        /// <summary>
        /// Initializes a new instance of CartController
        /// </summary>
        public CartController(ICartService cartService, IProductService productService)
        {
            _cartService = cartService;
            _productService = productService;
        }

        /// <summary>
        /// Displays shopping cart page
        /// </summary>
        [HttpGet]
        [Route("")]
        public async Task<IActionResult> Index()
        {
            try
            {
                var sessionId = GetSessionId();
                var cart = await _cartService.GetCartAsync(sessionId);
                
                return View(cart);
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra khi tải giỏ hàng";
                return View();
            }
        }

        /// <summary>
        /// Adds product to cart
        /// </summary>
        [HttpPost]
        [Route("add")]
        public async Task<IActionResult> AddToCart(long productId, int quantity = 1)
        {
            try
            {
                // Validate product exists and is available
                var product = await _productService.GetProductByIdAsync(productId);
                if (product == null)
                {
                    return Json(new { success = false, message = "Sản phẩm không tồn tại" });
                }

                if (!await _productService.IsProductAvailableAsync(productId))
                {
                    return Json(new { success = false, message = "Sản phẩm hiện không có sẵn" });
                }

                var sessionId = GetSessionId();
                var result = await _cartService.AddToCartAsync(sessionId, productId, quantity);

                if (result)
                {
                    var cartCount = await _cartService.GetCartItemsCountAsync(sessionId);
                    var cartTotal = await _cartService.GetCartTotalAsync(sessionId);
                    
                    return Json(new
                    {
                        success = true,
                        message = "Đã thêm sản phẩm vào giỏ hàng",
                        cartCount = cartCount,
                        cartTotal = cartTotal
                    });
                }

                return Json(new { success = false, message = "Có lỗi xảy ra khi thêm sản phẩm" });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        /// <summary>
        /// Updates cart item quantity
        /// </summary>
        [HttpPost]
        [Route("update")]
        public async Task<IActionResult> UpdateQuantity(long productId, int quantity)
        {
            try
            {
                if (quantity <= 0)
                {
                    return await RemoveFromCart(productId);
                }

                var sessionId = GetSessionId();
                var result = await _cartService.UpdateCartItemAsync(sessionId, productId, quantity);

                if (result)
                {
                    var cartCount = await _cartService.GetCartItemsCountAsync(sessionId);
                    var cartTotal = await _cartService.GetCartTotalAsync(sessionId);
                    
                    return Json(new
                    {
                        success = true,
                        message = "Đã cập nhật số lượng",
                        cartCount = cartCount,
                        cartTotal = cartTotal
                    });
                }

                return Json(new { success = false, message = "Có lỗi xảy ra khi cập nhật" });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        /// <summary>
        /// Removes product from cart
        /// </summary>
        [HttpPost]
        [Route("remove")]
        public async Task<IActionResult> RemoveFromCart(long productId)
        {
            try
            {
                var sessionId = GetSessionId();
                var result = await _cartService.RemoveFromCartAsync(sessionId, productId);

                if (result)
                {
                    var cartCount = await _cartService.GetCartItemsCountAsync(sessionId);
                    var cartTotal = await _cartService.GetCartTotalAsync(sessionId);
                    
                    return Json(new
                    {
                        success = true,
                        message = "Đã xóa sản phẩm khỏi giỏ hàng",
                        cartCount = cartCount,
                        cartTotal = cartTotal
                    });
                }

                return Json(new { success = false, message = "Có lỗi xảy ra khi xóa sản phẩm" });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        /// <summary>
        /// Clears entire cart
        /// </summary>
        [HttpPost]
        [Route("clear")]
        public async Task<IActionResult> ClearCart()
        {
            try
            {
                var sessionId = GetSessionId();
                var result = await _cartService.ClearCartAsync(sessionId);

                if (result)
                {
                    return Json(new
                    {
                        success = true,
                        message = "Đã xóa tất cả sản phẩm khỏi giỏ hàng",
                        cartCount = 0,
                        cartTotal = 0
                    });
                }

                return Json(new { success = false, message = "Có lỗi xảy ra khi xóa giỏ hàng" });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        /// <summary>
        /// Gets cart items count (AJAX)
        /// </summary>
        [HttpGet]
        [Route("count")]
        public async Task<IActionResult> GetCartCount()
        {
            try
            {
                var sessionId = GetSessionId();
                var count = await _cartService.GetCartItemsCountAsync(sessionId);
                
                return Json(new { count = count });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { count = 0 });
            }
        }

        /// <summary>
        /// Gets cart total amount (AJAX)
        /// </summary>
        [HttpGet]
        [Route("total")]
        public async Task<IActionResult> GetCartTotal()
        {
            try
            {
                var sessionId = GetSessionId();
                var total = await _cartService.GetCartTotalAsync(sessionId);
                
                return Json(new { total = total });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { total = 0 });
            }
        }

        /// <summary>
        /// Gets or creates session ID for cart
        /// </summary>
        private string GetSessionId()
        {
            var sessionId = HttpContext.Session.GetString("CartSessionId");
            if (string.IsNullOrEmpty(sessionId))
            {
                sessionId = Guid.NewGuid().ToString();
                HttpContext.Session.SetString("CartSessionId", sessionId);
            }
            return sessionId;
        }
    }
}