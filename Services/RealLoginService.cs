using SportsStore.Models;
using SportsStore.Services.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace SportsStore.Services
{
    // Proxy Pattern - Real Subject
    // Chứa logic đăng nhập thực sự: kiểm tra email, mật khẩu trong database
    public class RealLoginService : ILoginService
    {
        private readonly DB_Entities _db;

        public RealLoginService(DB_Entities db)
        {
            _db = db;
        }

        public LoginResult Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                return new LoginResult
                {
                    Success = false,
                    Message = "Vui lòng nhập đầy đủ email và mật khẩu!"
                };
            }

            var hashedPassword = GetMD5(password);
            var user = _db.Users.FirstOrDefault(s => s.email == email && s.password == hashedPassword);

            if (user != null)
            {
                var userRole = string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role.Trim();
                var fullName = ((user.FirstName ?? "") + " " + (user.LastName ?? "")).Trim();

                return new LoginResult
                {
                    Success = true,
                    Message = "Đăng nhập thành công!",
                    UserId = user.idUser,
                    FullName = fullName,
                    Email = user.email ?? "",
                    Role = userRole
                };
            }
            else
            {
                // Kiểm tra email có tồn tại không
                var emailExists = _db.Users.Any(u => u.email == email);
                return new LoginResult
                {
                    Success = false,
                    Message = emailExists ? "Mật khẩu không đúng!" : "Email không tồn tại trong hệ thống!"
                };
            }
        }

        // Hàm mã hóa MD5
        private static string GetMD5(string str)
        {
            if (string.IsNullOrEmpty(str))
                return string.Empty;

            using (MD5 md5 = MD5.Create())
            {
                byte[] fromData = Encoding.UTF8.GetBytes(str);
                byte[] targetData = md5.ComputeHash(fromData);
                return BitConverter.ToString(targetData).Replace("-", "").ToLower();
            }
        }
    }
}
