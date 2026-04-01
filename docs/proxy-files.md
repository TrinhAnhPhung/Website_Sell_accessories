# Proxy Pattern cho chức năng đăng nhập (Login)

Tài liệu này tổng hợp toàn bộ phần “Proxy Pattern” đang có trong dự án: danh sách file liên quan, vai trò từng lớp, luồng chạy khi đăng nhập, cách hiển thị lockout trên UI và các lưu ý quan trọng.

## 1) Danh sách file có chứa "proxy"

Tiêu chí tìm kiếm: chứa chuỗi `proxy` (không phân biệt hoa/thường), loại trừ `.git/`, `bin/`, `obj/`, `publish/` và không tính file tài liệu này.

- `Program.cs`
- `Controllers/HomeController.cs`
- `Services/Interfaces/ILoginService.cs`
- `Services/RealLoginService.cs`
- `Services/LoginProxyService.cs`
- `Views/Home/Login.cshtml`

## 2) Proxy Pattern ở đây là gì?

“Proxy” trong dự án này là *mẫu thiết kế Proxy* (không phải proxy server). Ý tưởng là:

- Controller chỉ gọi `ILoginService.Login(...)`.
- `LoginProxyService` đứng “ở giữa” để thêm rule kiểm soát truy cập (đếm số lần sai, khóa tạm thời…).
- `RealLoginService` chứa logic đăng nhập “thật” (check DB, trả kết quả).

## 3) Vai trò từng thành phần (mapping theo code)

- **Subject Interface**: `Services/Interfaces/ILoginService.cs`
  - Khai báo hàm `Login(string email, string password)`.
  - Định nghĩa DTO kết quả `LoginResult` (Success/Message/IsLockedOut/RemainingSeconds/FailedAttempts + thông tin user).
- **Real Subject**: `Services/RealLoginService.cs`
  - Validate input, băm mật khẩu (MD5), query `_db.Users` để kiểm tra email/password.
  - Trả `LoginResult` thành công/thất bại (kèm thông tin UserId/FullName/Email/Role khi thành công).
- **Proxy**: `Services/LoginProxyService.cs`
  - Bọc `RealLoginService` để kiểm soát đăng nhập thất bại:
    - Theo dõi số lần sai theo email (in-memory).
    - Khóa tạm thời sau khi sai quá ngưỡng.
    - Reset bộ đếm khi đăng nhập đúng hoặc hết thời gian khóa.
- **Client**: `Controllers/HomeController.cs`
  - Inject `ILoginService` và gọi `_loginService.Login(email, password)` thay vì truy vấn DB trực tiếp.
- **DI wiring (quan trọng nhất để Proxy hoạt động)**: `Program.cs`
  - Đăng ký `ILoginService` map đến `LoginProxyService`.
  - Đăng ký `RealLoginService` để Proxy có thể gọi service thật.
- **UI lockout**: `Views/Home/Login.cshtml`
  - Khi Controller trả về `ViewBag.isLockedOut/remainingSeconds`, view sẽ hiển thị cảnh báo + countdown và disable form tạm thời.

## 4) Luồng chạy khi người dùng đăng nhập

1. Người dùng mở trang đăng nhập: `GET /Home/Login` → trả view `Views/Home/Login.cshtml`.
2. Người dùng submit form: `POST /Home/Login`.
3. Trong `Controllers/HomeController.cs`, action `Login(email, password, rememberMe)` gọi:
   - `_loginService.Login(email, password)` (thực tế chạy Proxy vì DI đã map `ILoginService` → `LoginProxyService`).
4. `LoginProxyService` xử lý:
   - Nếu email đang bị khóa → trả `LoginResult.IsLockedOut=true` và `RemainingSeconds`.
   - Nếu chưa khóa → gọi `RealLoginService.Login(...)` để kiểm tra DB:
     - Nếu đúng → reset bộ đếm/lockout.
     - Nếu sai → tăng bộ đếm; đủ ngưỡng thì đặt lockout và sửa message.
5. Controller nhận `LoginResult`:
   - Nếu `IsLockedOut` → set `ViewBag.isLockedOut/remainingSeconds/error` và trả lại view.
   - Nếu `Success` → set Session (và Cookie “RememberMe” nếu tick) rồi redirect theo role.
   - Nếu thất bại (chưa khóa) → hiển thị lỗi và số lần sai.

## 5) Rule lockout hiện tại (đúng theo `LoginProxyService`)

- `MaxFailedAttempts = 3`
- `LockoutDurationSeconds = 5`
- Key đếm theo email đã chuẩn hóa: `email.ToLower().Trim()`
- Lưu trạng thái bằng `static ConcurrentDictionary` (in-memory)
  - `_failedAttempts[email] = số lần sai`
  - `_lockoutTime[email] = thời điểm hết khóa`

## 6) Cấu hình DI (tóm tắt)

Trong `Program.cs` có cấu hình để toàn hệ thống luôn đi qua Proxy:

```csharp
builder.Services.AddScoped<RealLoginService>();
builder.Services.AddScoped<ILoginService, LoginProxyService>();
```

Tức là `HomeController` inject `ILoginService` sẽ nhận `LoginProxyService`, còn Proxy sẽ gọi `RealLoginService`.

## 7) UI hiển thị “bị khóa tạm thời”

Trong `Views/Home/Login.cshtml`:

- Nếu `ViewBag.isLockedOut == true` thì render block cảnh báo có `@ViewBag.remainingSeconds`.
- JS ở cuối trang chạy countdown, disable nút đăng nhập và input; khi hết giờ thì enable lại và đổi thông báo.

## 8) Lưu ý quan trọng (để bạn hiểu đúng hạn chế)

- Vì dùng `static ConcurrentDictionary` nên lockout **chỉ nằm trong RAM**:
  - Restart app là mất trạng thái.
  - Nếu chạy nhiều instance (scale-out) thì mỗi instance đếm một kiểu (không đồng bộ).
- `RealLoginService` đang băm mật khẩu bằng **MD5** (không phù hợp cho production). Nếu cần chuẩn hơn, nên dùng ASP.NET Identity hoặc thuật toán hash mật khẩu chuyên dụng (bcrypt/Argon2/PBKDF2 có salt).
