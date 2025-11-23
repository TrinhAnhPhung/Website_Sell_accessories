using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;

namespace SportsStore.Filters
{
    public class AdminAuthorizationFilter : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var role = context.HttpContext.Session.GetString("Role");
            
            // Kiểm tra Role với so sánh không phân biệt hoa thường và trim whitespace
            if (string.IsNullOrWhiteSpace(role))
            {
                // Session chưa có Role, chuyển về login
                context.Result = new RedirectToActionResult("Login", "Home", null);
                return;
            }
            
            var roleTrimmed = role.Trim();
            if (!string.Equals(roleTrimmed, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                // Role không phải Admin, chuyển về login
                context.Result = new RedirectToActionResult("Login", "Home", null);
                return;
            }
            
            // Role là Admin, cho phép tiếp tục
            base.OnActionExecuting(context);
        }
    }
}
