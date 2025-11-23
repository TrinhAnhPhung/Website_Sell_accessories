using SportsStore.Models;

namespace SportsStore.Services.Interfaces
{
    /// <summary>
    /// Service interface for discount code management
    /// </summary>
    public interface IDiscountService
    {
        /// <summary>
        /// Validates and applies discount code
        /// </summary>
        Task<(bool isValid, DiscountCode discount, string message)> ValidateDiscountCodeAsync(string code, decimal orderTotal);

        /// <summary>
        /// Calculates discount amount for given order total
        /// </summary>
        Task<decimal> CalculateDiscountAsync(DiscountCode discount, decimal orderTotal);

        /// <summary>
        /// Gets all discount codes for admin
        /// </summary>
        Task<IEnumerable<DiscountCode>> GetAllDiscountCodesAsync();

        /// <summary>
        /// Creates a new discount code
        /// </summary>
        Task<bool> CreateDiscountCodeAsync(DiscountCode discountCode);

        /// <summary>
        /// Updates existing discount code
        /// </summary>
        Task<bool> UpdateDiscountCodeAsync(DiscountCode discountCode);

        /// <summary>
        /// Deactivates discount code
        /// </summary>
        Task<bool> DeactivateDiscountCodeAsync(int discountId);

        /// <summary>
        /// Gets active discount codes
        /// </summary>
        Task<IEnumerable<DiscountCode>> GetActiveDiscountCodesAsync();

        /// <summary>
        /// Checks if discount code usage limit is reached
        /// </summary>
        Task<bool> CanUseDiscountCodeAsync(string code, long? userId = null);
    }
}