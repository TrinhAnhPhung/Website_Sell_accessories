# Hướng dẫn Proxy Pattern

## 🎯 Mục tiêu
Chèn một lớp bảo vệ mỏng trước `RealLoginService` để áp dụng throttling, khoá tạm thời sau nhiều lần sai và chèn thêm telemetry mà không thay đổi logic xác thực gốc.

## 📁 Cấu trúc thư mục & mã nguồn
| Đường dẫn | Vai trò |
|-----------|---------|
| Services/Interfaces/ILoginService.cs | Giao diện chung trả về `LoginResult`. |
| Services/RealLoginService.cs | Thực thi thật: băm mật khẩu, truy vấn `DB_Entities.Users`, trả về quyền hạn. |
| Services/LoginProxyService.cs | Proxy: kiểm tra `_failedAttempts`, `_lockoutTime`, thực thi chính sách khoá 5 giây sau 3 lần sai. |
| Models/LoginResult.cs | DTO chứa `Success`, `Role`, `IsLockedOut`, `RemainingSeconds`. |
| Controllers/AuthController.cs (hoặc tương đương) | Inject `ILoginService`, hoàn toàn không biết proxy tồn tại.

## ⚙️ Quy trình thực thi
1. `ILoginService` được đăng ký với DI bằng `LoginProxyService`; controller chỉ gọi `LoginAsync`.
2. Proxy chuẩn hoá email, kiểm tra dictionary tĩnh:
   - Nếu khoá còn hiệu lực, trả kết quả `IsLockedOut=true` và thông báo thời gian còn lại.
   - Nếu được phép thử, tăng bộ đếm `_failedAttempts[email]` trước khi gọi dịch vụ thật.
3. Khi `RealLoginService` trả về thành công, proxy reset bộ đếm và xoá khoá.
4. Khi thất bại, proxy cập nhật số lần và nếu vượt `MaxFailedAttempts`, gán `_lockoutTime[email] = DateTime.UtcNow + Duration`.

## 🧩 Ví dụ mã
```csharp
// Services/LoginProxyService.cs (rút gọn)
public sealed class LoginProxyService : ILoginService
{
    private static readonly Dictionary<string, int> _failedAttempts = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, DateTime> _lockoutTime = new(StringComparer.OrdinalIgnoreCase);
    private const int MaxFailedAttempts = 3;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromSeconds(5);

    private readonly RealLoginService _realLoginService;
    private readonly ILogger<LoginProxyService> _logger;

    public LoginProxyService(RealLoginService realLoginService, ILogger<LoginProxyService> logger)
    {
        _realLoginService = realLoginService;
        _logger = logger;
    }

    public async Task<LoginResult> LoginAsync(string email, string password)
    {
        email = email.Trim().ToLowerInvariant();

        if (_lockoutTime.TryGetValue(email, out var blockedUntil) && blockedUntil > DateTime.UtcNow)
        {
            return LoginResult.LockedOut((blockedUntil - DateTime.UtcNow).Seconds);
        }

        var result = await _realLoginService.LoginAsync(email, password);
        if (result.Success)
        {
            _failedAttempts.Remove(email);
            _lockoutTime.Remove(email);
            return result;
        }

        var failed = _failedAttempts.TryGetValue(email, out var count) ? count + 1 : 1;
        _failedAttempts[email] = failed;
        if (failed >= MaxFailedAttempts)
        {
            _lockoutTime[email] = DateTime.UtcNow + LockoutDuration;
            return LoginResult.LockedOut((int)LockoutDuration.TotalSeconds);
        }

        return result with { Message = $"Sai thông tin. Số lần thử còn lại: {MaxFailedAttempts - failed}" };
    }
}
```

## ✅ Checklist triển khai
- [ ] Đăng ký DI: `builder.Services.AddScoped<RealLoginService>(); builder.Services.AddScoped<ILoginService, LoginProxyService>();`
- [ ] Bề mặt `LoginResult` phải truyền đủ thông tin (thông báo, thời gian khoá) để UI hiển thị cho người dùng.
- [ ] Xem xét chuyển dict tĩnh sang `IMemoryCache` nếu cần scale nhiều instance.
- [ ] Ghi log `warning` mỗi khi user bị khoá để dễ truy vết hành vi bất thường.

## 🧪 Gợi ý kiểm thử
- Unit test `RealLoginService` bằng InMemory DB để đảm bảo xác thực đúng sai chuẩn.
- Unit test proxy bằng fake `ILoginService` để mô phỏng kết quả thành công/thất bại, xác minh số lần khoá.
- Test tích hợp controller: gửi 3 request sai liên tiếp, đảm bảo response thứ 4 nhận thông báo khoá tạm.
