using SportsStore.Services.Interfaces;
using System.Collections.Concurrent;

namespace SportsStore.Services
{
    // Proxy Pattern - Proxy
    // Kiểm soát truy cập đến RealLoginService:
    // - Theo dõi số lần đăng nhập thất bại theo email
    // - Khóa đăng nhập 5 giây sau 3 lần thất bại liên tiếp
    // - Reset bộ đếm khi đăng nhập thành công hoặc hết thời gian khóa
    public class LoginProxyService : ILoginService
    {
        private readonly RealLoginService _realLoginService;

        // Lưu trữ số lần đăng nhập thất bại theo email
        private static readonly ConcurrentDictionary<string, int> _failedAttempts = new();

        // Lưu trữ thời điểm bị khóa theo email
        private static readonly ConcurrentDictionary<string, DateTime> _lockoutTime = new();

        // Số lần thất bại tối đa trước khi khóa
        private const int MaxFailedAttempts = 3;

        // Thời gian khóa (giây)
        private const int LockoutDurationSeconds = 5;

        public LoginProxyService(RealLoginService realLoginService)
        {
            _realLoginService = realLoginService;
        }

        public LoginResult Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email))
            {
                return new LoginResult
                {
                    Success = false,
                    Message = "Vui lòng nhập đầy đủ email và mật khẩu!"
                };
            }

            var normalizedEmail = email.ToLower().Trim();

            // Bước 1: Kiểm tra tài khoản có đang bị khóa không
            if (_lockoutTime.TryGetValue(normalizedEmail, out DateTime lockoutEnd))
            {
                var remaining = (lockoutEnd - DateTime.Now).TotalSeconds;
                if (remaining > 0)
                {
                    // Vẫn đang trong thời gian khóa
                    return new LoginResult
                    {
                        Success = false,
                        IsLockedOut = true,
                        RemainingSeconds = (int)Math.Ceiling(remaining),
                        Message = $"Tài khoản tạm thời bị khóa. Vui lòng thử lại sau {(int)Math.Ceiling(remaining)} giây.",
                        FailedAttempts = MaxFailedAttempts
                    };
                }
                else
                {
                    // Đã hết thời gian khóa → reset
                    _lockoutTime.TryRemove(normalizedEmail, out _);
                    _failedAttempts.TryRemove(normalizedEmail, out _);
                }
            }

            // Bước 2: Gọi RealLoginService để thực hiện đăng nhập thực sự
            var result = _realLoginService.Login(email, password);

            if (result.Success)
            {
                // Đăng nhập thành công → reset bộ đếm thất bại
                _failedAttempts.TryRemove(normalizedEmail, out _);
                _lockoutTime.TryRemove(normalizedEmail, out _);
            }
            else
            {
                // Đăng nhập thất bại → tăng bộ đếm
                var attempts = _failedAttempts.AddOrUpdate(normalizedEmail, 1, (key, current) => current + 1);
                result.FailedAttempts = attempts;

                if (attempts >= MaxFailedAttempts)
                {
                    // Đã đạt giới hạn → khóa tài khoản
                    var lockoutEndTime = DateTime.Now.AddSeconds(LockoutDurationSeconds);
                    _lockoutTime[normalizedEmail] = lockoutEndTime;

                    result.IsLockedOut = true;
                    result.RemainingSeconds = LockoutDurationSeconds;
                    result.Message = $"Bạn đã nhập sai {MaxFailedAttempts} lần. Tài khoản bị khóa trong {LockoutDurationSeconds} giây.";
                }
                else
                {
                    var remainingAttempts = MaxFailedAttempts - attempts;
                    result.Message += $" (Còn {remainingAttempts} lần thử)";
                }
            }

            return result;
        }
    }
}
