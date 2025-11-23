using System.ComponentModel.DataAnnotations;

namespace SportsStore.Models.Auth
{
    /// <summary>
    /// View model for user login
    /// </summary>
    public class LoginViewModel
    {
        /// <summary>
        /// User's email address
        /// </summary>
        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// User's password
        /// </summary>
        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Remember user login
        /// </summary>
        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool RememberMe { get; set; }

        /// <summary>
        /// Return URL after successful login
        /// </summary>
        public string ReturnUrl { get; set; } = "/";
    }
}