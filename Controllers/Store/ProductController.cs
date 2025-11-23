using Microsoft.AspNetCore.Mvc;
using SportsStore.Models.ViewModels;
using SportsStore.Services.Interfaces;

namespace SportsStore.Controllers.Store
{
    /// <summary>
    /// Controller for product-related operations in the store
    /// </summary>
    [Route("products")]
    public class ProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly IUserService _userService;

        /// <summary>
        /// Initializes a new instance of ProductController
        /// </summary>
        public ProductController(IProductService productService, IUserService userService)
        {
            _productService = productService;
            _userService = userService;
        }

        /// <summary>
        /// Displays all products with filtering and pagination
        /// </summary>
        [HttpGet]
        [Route("")]
        [Route("all")]
        public async Task<IActionResult> Index(
            string search = null,
            string category = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string sortBy = "Mới nhất",
            int page = 1,
            int pageSize = 12)
        {
            try
            {
                var viewModel = await _productService.GetProductsAsync(
                    search, category, minPrice, maxPrice, sortBy, page, pageSize);

                return View(viewModel);
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra khi tải danh sách sản phẩm";
                return View(new ProductIndexViewModel());
            }
        }

        /// <summary>
        /// Displays product detail page
        /// </summary>
        [HttpGet]
        [Route("{id:long}")]
        public async Task<IActionResult> Detail(long id)
        {
            try
            {
                var product = await _productService.GetProductByIdAsync(id);
                
                if (product == null)
                {
                    return NotFound("Sản phẩm không tồn tại");
                }

                // Get related products
                var relatedProducts = await _productService.GetProductsByCategoryAsync(product.Category);
                
                ViewBag.RelatedProducts = relatedProducts.Where(p => p.ProductID != id).Take(4);
                
                return View(product);
            }
            catch (Exception ex)
            {
                // Log error
                return NotFound("Không thể tải thông tin sản phẩm");
            }
        }

        /// <summary>
        /// Gets products by category
        /// </summary>
        [HttpGet]
        [Route("category/{category}")]
        public async Task<IActionResult> Category(
            string category,
            string search = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string sortBy = "Mới nhất",
            int page = 1,
            int pageSize = 12)
        {
            try
            {
                var viewModel = await _productService.GetProductsAsync(
                    search, category, minPrice, maxPrice, sortBy, page, pageSize);

                ViewBag.CategoryName = category;
                
                return View("Index", viewModel);
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra khi tải danh mục sản phẩm";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Searches products by keyword
        /// </summary>
        [HttpGet]
        [Route("search")]
        public async Task<IActionResult> Search(
            string q,
            string category = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string sortBy = "Mới nhất",
            int page = 1,
            int pageSize = 12)
        {
            try
            {
                var viewModel = await _productService.GetProductsAsync(
                    q, category, minPrice, maxPrice, sortBy, page, pageSize);

                ViewBag.SearchTerm = q;
                
                return View("Index", viewModel);
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra khi tìm kiếm sản phẩm";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Toggle product in user's favorites
        /// </summary>
        [HttpPost]
        [Route("favorite/{productId:long}")]
        public async Task<IActionResult> ToggleFavorite(long productId)
        {
            try
            {
                // Check if user is logged in
                var userIdClaim = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out long userId))
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập để sử dụng tính năng này" });
                }

                var result = await _userService.ToggleFavoriteAsync(userId, productId);
                
                return Json(new { success = result, message = result ? "Đã thêm vào yêu thích" : "Đã xóa khỏi yêu thích" });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        /// <summary>
        /// Gets user's favorite products
        /// </summary>
        [HttpGet]
        [Route("favorites")]
        public async Task<IActionResult> Favorites(int page = 1, int pageSize = 12)
        {
            try
            {
                // Check if user is logged in
                var userIdClaim = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userIdClaim) || !long.TryParse(userIdClaim, out long userId))
                {
                    TempData["Error"] = "Vui lòng đăng nhập để xem danh sách yêu thích";
                    return RedirectToAction("Login", "Account");
                }

                var favorites = await _userService.GetUserFavoritesAsync(userId);
                
                // Simple pagination for favorites
                var pagedFavorites = favorites
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize);

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = (int)Math.Ceiling((double)favorites.Count() / pageSize);
                ViewBag.TotalFavorites = favorites.Count();
                
                return View(pagedFavorites);
            }
            catch (Exception ex)
            {
                // Log error
                TempData["Error"] = "Có lỗi xảy ra khi tải danh sách yêu thích";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Gets price range for filtering (AJAX)
        /// </summary>
        [HttpGet]
        [Route("price-range")]
        public async Task<IActionResult> GetPriceRange()
        {
            try
            {
                var priceRange = await _productService.GetPriceRangeAsync();
                return Json(new { min = priceRange.min, max = priceRange.max });
            }
            catch (Exception ex)
            {
                // Log error
                return Json(new { min = 0, max = 1000000 });
            }
        }
    }
}