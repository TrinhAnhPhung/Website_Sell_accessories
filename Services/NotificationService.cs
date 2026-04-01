using Microsoft.EntityFrameworkCore;
using SportsStore.Models;
using System.Text.Json;
using System.Net.Http;
using System.Linq;

namespace SportsStore.Services
{
    /// <summary>
    /// Service xử lý push notifications
    /// </summary>
    public interface INotificationService
    {
        Task<bool> SendOrderUpdateNotificationAsync(int orderId, OrderStatus status, string message);
        Task<bool> SendPromotionNotificationAsync(int userId, string title, string message, string actionUrl = null);
        Task<bool> SendNotificationToAllUsersAsync(string title, string message, NotificationType type);
        Task<bool> RegisterDeviceTokenAsync(int userId, string deviceToken, string platform);
        Task<List<PushNotification>> GetUserNotificationsAsync(int userId, int page = 1, int pageSize = 20);
        Task<bool> MarkNotificationAsReadAsync(int notificationId, int userId);
        Task<bool> MarkAllNotificationsAsReadAsync(int userId);
        Task<int> GetUnreadNotificationCountAsync(int userId);
        Task<bool> SendWebPushNotificationAsync(string deviceToken, string title, string message, string url = null);
    }

    public class NotificationService : INotificationService
    {
        private readonly DB_Entities _context;
        private readonly ILogger<NotificationService> _logger;
        private readonly HttpClient _httpClient;
        private readonly string _vapidPublicKey;
        private readonly string _vapidPrivateKey;

        public NotificationService(
            DB_Entities context,
            ILogger<NotificationService> logger,
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _context = context;
            _logger = logger;
            _httpClient = httpClient;
            _vapidPublicKey = configuration["WebPush:PublicKey"] ?? "";
            _vapidPrivateKey = configuration["WebPush:PrivateKey"] ?? "";
        }

        public async Task<bool> SendOrderUpdateNotificationAsync(int orderId, OrderStatus status, string message)
        {
            try
            {
                var order = await _context.Orders
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.OrderID == orderId);

                if (order?.User == null) return false;

                var title = GetOrderStatusTitle(status);
                var fullMessage = $"Đơn hàng #{orderId}: {message}";
                
                var notification = new PushNotification
                {
                    UserId = order.UserID,
                    OrderId = orderId,
                    Title = title,
                    Message = fullMessage,
                    Type = NotificationType.OrderUpdate,
                    Priority = GetOrderStatusPriority(status),
                    ActionUrl = $"/Home/OrderDetail/{orderId}",
                    Icon = "/images/icons/order-update.png",
                    ExpiryDate = DateTime.Now.AddDays(7)
                };

                _context.PushNotifications.Add(notification);
                await _context.SaveChangesAsync();

                // Gửi push notification đến devices
                await SendNotificationToUserDevicesAsync(order.UserID, title, fullMessage, $"/Order/Details/{orderId}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending order update notification for order {OrderId}", orderId);
                return false;
            }
        }

        public async Task<bool> SendPromotionNotificationAsync(int userId, string title, string message, string actionUrl = null)
        {
            try
            {
                var notification = new PushNotification
                {
                    UserId = userId,
                    Title = title,
                    Message = message,
                    Type = NotificationType.Promotion,
                    Priority = NotificationPriority.Normal,
                    ActionUrl = actionUrl ?? "/",
                    Icon = "/images/icons/promotion.png",
                    ExpiryDate = DateTime.Now.AddDays(30)
                };

                _context.PushNotifications.Add(notification);
                await _context.SaveChangesAsync();

                await SendNotificationToUserDevicesAsync(userId, title, message, actionUrl);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending promotion notification to user {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> SendNotificationToAllUsersAsync(string title, string message, NotificationType type)
        {
            try
            {
                var activeUsers = await _context.Users
                    .Where(u => u.Role == "User")
                    .Select(u => u.idUser)
                    .ToListAsync();

                var notifications = activeUsers.Select(userId => new PushNotification
                {
                    UserId = userId,
                    Title = title,
                    Message = message,
                    Type = type,
                    Priority = NotificationPriority.Normal,
                    Icon = "/images/icons/system.png",
                    ExpiryDate = DateTime.Now.AddDays(30)
                }).ToList();

                _context.PushNotifications.AddRange(notifications);
                await _context.SaveChangesAsync();

                // Gửi đến tất cả devices (background task)
                _ = Task.Run(async () =>
                {
                    foreach (var userId in activeUsers)
                    {
                        await SendNotificationToUserDevicesAsync(userId, title, message);
                        await Task.Delay(100); // Throttle để tránh spam
                    }
                });

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending broadcast notification");
                return false;
            }
        }

        public async Task<bool> RegisterDeviceTokenAsync(int userId, string deviceToken, string platform)
        {
            try
            {
                var existingToken = await _context.UserDeviceTokens
                    .FirstOrDefaultAsync(udt => udt.UserId == userId && udt.DeviceToken == deviceToken);

                if (existingToken != null)
                {
                    existingToken.LastActiveDate = DateTime.Now;
                    existingToken.IsActive = true;
                }
                else
                {
                    var newToken = new UserDeviceToken
                    {
                        UserId = userId,
                        DeviceToken = deviceToken,
                        Platform = platform,
                        IsActive = true
                    };

                    _context.UserDeviceTokens.Add(newToken);
                }

                return await _context.SaveChangesAsync() > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering device token for user {UserId}", userId);
                return false;
            }
        }

        public async Task<List<PushNotification>> GetUserNotificationsAsync(int userId, int page = 1, int pageSize = 20)
        {
            var currentTime = DateTime.UtcNow;
            return await _context.PushNotifications
                .Where(pn => pn.UserId == userId && pn.ExpiryDate > currentTime)
                .OrderByDescending(pn => pn.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<bool> MarkNotificationAsReadAsync(int notificationId, int userId)
        {
            try
            {
                var notification = await _context.PushNotifications
                    .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

                if (notification == null)
                {
                    return false;
                }

                notification.MarkAsRead();
                return await _context.SaveChangesAsync() > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking notification {NotificationId} as read for user {UserId}", notificationId, userId);
                return false;
            }
        }

        public async Task<bool> MarkAllNotificationsAsReadAsync(int userId)
        {
            try
            {
                var notifications = await _context.PushNotifications
                    .Where(pn => pn.UserId == userId && !pn.IsRead)
                    .ToListAsync();

                if (!notifications.Any())
                {
                    return true;
                }

                foreach (var notification in notifications)
                {
                    notification.MarkAsRead();
                }

                return await _context.SaveChangesAsync() > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking all notifications as read for user {UserId}", userId);
                return false;
            }
        }

        public async Task<int> GetUnreadNotificationCountAsync(int userId)
        {
            var currentTime = DateTime.UtcNow;
            return await _context.PushNotifications
                .CountAsync(pn => pn.UserId == userId && !pn.IsRead && pn.ExpiryDate > currentTime);
        }

        public async Task<bool> SendWebPushNotificationAsync(string deviceToken, string title, string message, string url = null)
        {
            try
            {
                // Sử dụng Web Push Protocol
                // Trong thực tế cần implement với library như WebPush
                var payload = new
                {
                    title = title,
                    body = message,
                    icon = "/images/icons/logo-notification.png",
                    badge = "/images/icons/badge.png",
                    url = url ?? "/",
                    timestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds(),
                    actions = new[]
                    {
                        new { action = "view", title = "Xem chi tiết" },
                        new { action = "dismiss", title = "Đóng" }
                    },
                    data = new { url = url ?? "/" }
                };

                var payloadJson = JsonSerializer.Serialize(payload);
                
                // Mock implementation - trong thực tế sẽ gửi qua Web Push Service
                _logger.LogInformation("Web Push sent to {Token}: {Title} - {Message}", 
                    deviceToken?.Substring(0, 10) + "...", title, message);
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending web push notification");
                return false;
            }
        }

        private async Task SendNotificationToUserDevicesAsync(int userId, string title, string message, string url = null)
        {
            try
            {
                var userTokens = await _context.UserDeviceTokens
                    .Where(udt => udt.UserId == userId && udt.IsActive)
                    .ToListAsync();

                foreach (var token in userTokens)
                {
                    switch (token.Platform?.ToLower())
                    {
                        case "web":
                            await SendWebPushNotificationAsync(token.DeviceToken, title, message, url);
                            break;
                        case "android":
                        case "ios":
                            // Implement Firebase Cloud Messaging
                            await SendMobilePushNotificationAsync(token.DeviceToken, title, message, url, token.Platform);
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to user devices {UserId}", userId);
            }
        }

        private async Task<bool> SendMobilePushNotificationAsync(string deviceToken, string title, string message, string url, string platform)
        {
            try
            {
                // Mock implementation cho Firebase Cloud Messaging
                // Trong thực tế sẽ tích hợp với FCM API
                
                var fcmPayload = new
                {
                    to = deviceToken,
                    notification = new
                    {
                        title = title,
                        body = message,
                        icon = "ic_notification",
                        sound = "default",
                        click_action = url
                    },
                    data = new
                    {
                        url = url ?? "/",
                        timestamp = DateTimeOffset.Now.ToUnixTimeMilliseconds()
                    }
                };

                _logger.LogInformation("Mobile Push ({Platform}) sent to {Token}: {Title} - {Message}", 
                    platform, deviceToken?.Substring(0, 10) + "...", title, message);
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending mobile push notification");
                return false;
            }
        }

        private string GetOrderStatusTitle(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Processing => "Đang chuẩn bị hàng",
                OrderStatus.Shipped => "Đã giao cho đơn vị vận chuyển",
                OrderStatus.InTransit => "Đang giao hàng",
                OrderStatus.Delivered => "Giao hàng thành công",
                OrderStatus.Cancelled => "Đơn hàng đã bị hủy",
                OrderStatus.Returned => "Đơn hàng được trả lại",
                _ => "Cập nhật đơn hàng"
            };
        }

        private NotificationPriority GetOrderStatusPriority(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Delivered => NotificationPriority.High,
                OrderStatus.Cancelled => NotificationPriority.High,
                OrderStatus.Returned => NotificationPriority.High,
                OrderStatus.Shipped => NotificationPriority.Normal,
                OrderStatus.InTransit => NotificationPriority.Normal,
                _ => NotificationPriority.Low
            };
        }
    }

    /// <summary>
    /// Background service để xử lý notifications
    /// </summary>
    public class NotificationBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<NotificationBackgroundService> _logger;

        public NotificationBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<NotificationBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<DB_Entities>();
                    var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

                    // Xử lý các notification chưa gửi
                    var currentTime = DateTime.UtcNow;
                    var pendingNotifications = await context.PushNotifications
                        .Where(pn => !pn.IsSent && pn.ExpiryDate > currentTime)
                        .Take(50)
                        .ToListAsync();

                    foreach (var notification in pendingNotifications)
                    {
                        try
                        {
                            var userTokens = await context.UserDeviceTokens
                                .Where(udt => udt.UserId == notification.UserId && udt.IsActive)
                                .ToListAsync();

                            foreach (var token in userTokens)
                            {
                                await notificationService.SendWebPushNotificationAsync(
                                    token.DeviceToken, 
                                    notification.Title, 
                                    notification.Message, 
                                    notification.ActionUrl);
                            }

                            notification.MarkAsSent();
                            await context.SaveChangesAsync();
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error processing notification {NotificationId}", notification.Id);
                            notification.RetryCount++;
                            notification.ErrorMessage = ex.Message;
                        }
                    }

                    // Cleanup expired notifications
                    var expiredNotifications = await context.PushNotifications
                        .Where(pn => pn.ExpiryDate.HasValue && pn.ExpiryDate.Value < DateTime.Now)
                        .ToListAsync();

                    context.PushNotifications.RemoveRange(expiredNotifications);
                    await context.SaveChangesAsync();

                    // Chờ 30 giây trước khi chạy tiếp
                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in notification background service");
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
        }
    }
}