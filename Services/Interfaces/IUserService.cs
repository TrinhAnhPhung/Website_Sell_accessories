using SportsStore.Models;
using SportsStore.Models.Entities;
using SportsStore.Models.Auth;

namespace SportsStore.Services.Interfaces
{
    /// <summary>
    /// Service interface for user authentication and management
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// Registers a new user
        /// </summary>
        Task<(bool success, string message)> RegisterAsync(Users user);

        /// <summary>
        /// Authenticates user login
        /// </summary>
        Task<(bool success, Users user, string message)> LoginAsync(string email, string password);

        /// <summary>
        /// Gets user by ID
        /// </summary>
        Task<Users> GetUserByIdAsync(long userId);

        /// <summary>
        /// Gets user by email
        /// </summary>
        Task<Users> GetUserByEmailAsync(string email);

        /// <summary>
        /// Updates user profile
        /// </summary>
        Task<bool> UpdateUserAsync(Users user);

        /// <summary>
        /// Changes user password
        /// </summary>
        Task<bool> ChangePasswordAsync(long userId, string currentPassword, string newPassword);

        /// <summary>
        /// Validates if email is available for registration
        /// </summary>
        Task<bool> IsEmailAvailableAsync(string email);

        /// <summary>
        /// Gets user's favorite products
        /// </summary>
        Task<IEnumerable<FavoriteProduct>> GetUserFavoritesAsync(long userId);

        /// <summary>
        /// Toggles product in user's favorites
        /// </summary>
        Task<bool> ToggleFavoriteAsync(long userId, long productId);

        /// <summary>
        /// Gets user addresses
        /// </summary>
        Task<IEnumerable<UserAddress>> GetUserAddressesAsync(long userId);

        /// <summary>
        /// Validates admin user for initial setup
        /// </summary>
        Task<Users> ValidateAdminUserAsync(string email = "admin@moji.com");

        /// <summary>
        /// Checks if any admin user exists
        /// </summary>
        Task<bool> AdminExistsAsync();
    }
}