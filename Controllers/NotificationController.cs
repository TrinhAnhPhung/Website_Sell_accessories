using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using SportsStore.Services;
using System.Linq;

namespace SportsStore.Controllers
{
    [AutoValidateAntiforgeryToken]
    public class NotificationController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        private int? CurrentUserId => HttpContext.Session.GetInt32("idUser");

        [HttpGet]
        public async Task<IActionResult> Latest(int take = 5)
        {
            var userId = CurrentUserId;
            if (userId == null)
            {
                return Unauthorized();
            }

            take = Math.Clamp(take, 1, 20);
            var notifications = await _notificationService.GetUserNotificationsAsync(userId.Value, 1, take);
            var unreadCount = await _notificationService.GetUnreadNotificationCountAsync(userId.Value);

            var items = notifications.Select(n => new
            {
                id = n.Id,
                title = n.Title,
                message = n.Message,
                createdDate = n.CreatedDate.ToString("dd/MM/yyyy HH:mm"),
                isRead = n.IsRead,
                priority = n.Priority.ToString(),
                actionUrl = string.IsNullOrWhiteSpace(n.ActionUrl) ? Url.Action("OrderHistory", "Home") : n.ActionUrl,
                orderId = n.OrderId
            });

            return Json(new
            {
                success = true,
                unread = unreadCount,
                items
            });
        }

        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var userId = CurrentUserId;
            if (userId == null)
            {
                return Unauthorized();
            }

            var unreadCount = await _notificationService.GetUnreadNotificationCountAsync(userId.Value);
            return Json(new { success = true, unread = unreadCount });
        }

        public class MarkNotificationRequest
        {
            public int NotificationId { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead([FromBody] MarkNotificationRequest request)
        {
            var userId = CurrentUserId;
            if (userId == null)
            {
                return Unauthorized();
            }

            if (request == null || request.NotificationId <= 0)
            {
                return BadRequest();
            }

            var success = await _notificationService.MarkNotificationAsReadAsync(request.NotificationId, userId.Value);
            return Json(new { success });
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = CurrentUserId;
            if (userId == null)
            {
                return Unauthorized();
            }

            var success = await _notificationService.MarkAllNotificationsAsReadAsync(userId.Value);
            return Json(new { success });
        }
    }
}
