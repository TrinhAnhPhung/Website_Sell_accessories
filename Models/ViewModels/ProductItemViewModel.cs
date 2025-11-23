using System.ComponentModel.DataAnnotations;

namespace SportsStore.Models.ViewModels
{
    /// <summary>
    /// View model for individual product items in lists and grids
    /// </summary>
    public class ProductItemViewModel
    {
        /// <summary>
        /// Product identifier
        /// </summary>
        public long ProductID { get; set; }

        /// <summary>
        /// Product SKU/code
        /// </summary>
        public string SKU { get; set; } = string.Empty;

        /// <summary>
        /// Product name
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Product price
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Product image URL
        /// </summary>
        public string ImageUrl { get; set; } = string.Empty;

        /// <summary>
        /// Indicates if product is in user's favorites
        /// </summary>
        public bool IsFavorite { get; set; }

        /// <summary>
        /// Product category
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// Product description
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Stock quantity
        /// </summary>
        public int StockQuantity { get; set; }

        /// <summary>
        /// Indicates if product is in stock
        /// </summary>
        public bool IsInStock => StockQuantity > 0;
    }
}