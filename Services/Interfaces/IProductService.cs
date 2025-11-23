using SportsStore.Models;
using SportsStore.Models.ViewModels;

namespace SportsStore.Services.Interfaces
{
    /// <summary>
    /// Service interface for product management operations
    /// </summary>
    public interface IProductService
    {
        /// <summary>
        /// Gets all products with optional filtering and sorting
        /// </summary>
        Task<ProductIndexViewModel> GetProductsAsync(
            string search = null, 
            string category = null, 
            decimal? minPrice = null, 
            decimal? maxPrice = null, 
            string sortBy = "Mới nhất",
            int page = 1,
            int pageSize = 12);

        /// <summary>
        /// Gets product by ID
        /// </summary>
        Task<Product> GetProductByIdAsync(long productId);

        /// <summary>
        /// Gets products by category
        /// </summary>
        Task<IEnumerable<Product>> GetProductsByCategoryAsync(string category);

        /// <summary>
        /// Gets all product categories
        /// </summary>
        Task<IEnumerable<string>> GetCategoriesAsync();

        /// <summary>
        /// Gets featured/newest products for homepage
        /// </summary>
        Task<IEnumerable<Product>> GetFeaturedProductsAsync(int count = 8);

        /// <summary>
        /// Searches products by keyword
        /// </summary>
        Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm);

        /// <summary>
        /// Gets price range for filtering
        /// </summary>
        Task<(decimal min, decimal max)> GetPriceRangeAsync();

        /// <summary>
        /// Validates product availability
        /// </summary>
        Task<bool> IsProductAvailableAsync(long productId);
    }
}