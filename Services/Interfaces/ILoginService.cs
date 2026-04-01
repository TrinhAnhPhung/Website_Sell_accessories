namespace SportsStore.Services.Interfaces
{
    // Proxy Pattern - Subject Interface
    // Định nghĩa interface chung cho cả RealLoginService và LoginProxyService
    public interface ILoginService
    {
        LoginResult Login(string email, string password);
    }

    // Kết quả đăng nhập trả về từ service
    public class LoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool IsLockedOut { get; set; }
        public int RemainingSeconds { get; set; }
        public int FailedAttempts { get; set; }

        // Thông tin user khi đăng nhập thành công
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
    }
}
