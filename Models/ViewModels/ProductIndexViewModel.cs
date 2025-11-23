using SportsStore.Models;

namespace SportsStore.Models.ViewModels
{
    /// <summary>
    /// View model for product listing pages with pagination and filtering
    /// </summary>
    public class ProductIndexViewModel
    {
        /// <summary>
        /// List of products for current page
        /// </summary>
        public IEnumerable<Product> Products { get; set; } = new List<Product>();

        /// <summary>
        /// Current search term
        /// </summary>
        public string Search { get; set; } = string.Empty;

        /// <summary>
        /// Current category filter
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Minimum price filter
        /// </summary>
        public decimal? MinPrice { get; set; }

        /// <summary>
        /// Maximum price filter
        /// </summary>
        public decimal? MaxPrice { get; set; }

        /// <summary>
        /// Current sorting option
        /// </summary>
        public string SortBy { get; set; } = "Mới nhất";

        /// <summary>
        /// Current page number
        /// </summary>
        public int CurrentPage { get; set; } = 1;

        /// <summary>
        /// Total number of pages
        /// </summary>
        public int TotalPages { get; set; } = 1;

        /// <summary>
        /// Number of items per page
        /// </summary>
        public int PageSize { get; set; } = 12;

        /// <summary>
        /// Total number of products
        /// </summary>
        public int TotalProducts { get; set; }

        /// <summary>
        /// Available categories for filtering
        /// </summary>
        public IEnumerable<string> Categories { get; set; } = new List<string>();

        /// <summary>
        /// Price range for filtering
        /// </summary>
        public (decimal Min, decimal Max) PriceRange { get; set; }

        /// <summary>
        /// Check if there are previous pages
        /// </summary>
        public bool HasPreviousPage => CurrentPage > 1;

        /// <summary>
        /// Check if there are next pages
        /// </summary>
        public bool HasNextPage => CurrentPage < TotalPages;
    }
}