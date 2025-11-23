using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace SportsStore.Models
{
    public static class Cart
    {
        private const string CartSessionKey = "Cart";
        private const string DiscountSessionKey = "DiscountCode";
        private const string DiscountAmountSessionKey = "DiscountAmount";

        public static List<CartItem> GetCart(HttpContext httpContext)
        {
            var cartJson = httpContext.Session.GetString(CartSessionKey);
            if (string.IsNullOrEmpty(cartJson))
            {
                return new List<CartItem>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
            }
            catch
            {
                return new List<CartItem>();
            }
        }

        public static void SaveCart(HttpContext httpContext, List<CartItem> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            httpContext.Session.SetString(CartSessionKey, cartJson);
        }

        public static void AddToCart(HttpContext httpContext, Product product, int quantity = 1)
        {
            var cart = GetCart(httpContext);
            var existingItem = cart.FirstOrDefault(c => c.ProductID == product.ProductID);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    Name = product.Name,
                    SKU = product.SKU,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Quantity = quantity
                });
            }

            SaveCart(httpContext, cart);
        }

        public static void UpdateCartItem(HttpContext httpContext, long productId, int quantity)
        {
            var cart = GetCart(httpContext);
            var item = cart.FirstOrDefault(c => c.ProductID == productId);

            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Remove(item);
                }
                else
                {
                    item.Quantity = quantity;
                }
                SaveCart(httpContext, cart);
            }
        }

        public static void RemoveFromCart(HttpContext httpContext, long productId)
        {
            var cart = GetCart(httpContext);
            var item = cart.FirstOrDefault(c => c.ProductID == productId);
            if (item != null)
            {
                cart.Remove(item);
                SaveCart(httpContext, cart);
            }
        }

        public static void ClearCart(HttpContext httpContext)
        {
            httpContext.Session.Remove(CartSessionKey);
        }

        public static int GetCartCount(HttpContext httpContext)
        {
            var cart = GetCart(httpContext);
            return cart.Sum(c => c.Quantity);
        }

        public static decimal GetCartTotal(HttpContext httpContext)
        {
            var cart = GetCart(httpContext);
            return cart.Sum(c => c.SubTotal);
        }

        // Chức năng mã giảm giá
        public static void ApplyDiscountCode(HttpContext httpContext, string code, decimal discountAmount)
        {
            httpContext.Session.SetString(DiscountSessionKey, code);
            httpContext.Session.SetString(DiscountAmountSessionKey, discountAmount.ToString());
        }

        public static string GetDiscountCode(HttpContext httpContext)
        {
            return httpContext.Session.GetString(DiscountSessionKey) ?? string.Empty;
        }

        public static decimal GetDiscountAmount(HttpContext httpContext)
        {
            var discountAmountStr = httpContext.Session.GetString(DiscountAmountSessionKey);
            if (decimal.TryParse(discountAmountStr, out decimal amount))
                return amount;
            return 0;
        }

        public static void ClearDiscountCode(HttpContext httpContext)
        {
            httpContext.Session.Remove(DiscountSessionKey);
            httpContext.Session.Remove(DiscountAmountSessionKey);
        }

        public static decimal GetFinalTotal(HttpContext httpContext)
        {
            var total = GetCartTotal(httpContext);
            var discount = GetDiscountAmount(httpContext);
            return Math.Max(0, total - discount);
        }

        // Chức năng lưu cart vào localStorage/cookie
        public static void SaveCartToStorage(HttpContext httpContext)
        {
            var cart = GetCart(httpContext);
            var discountCode = GetDiscountCode(httpContext);
            var discountAmount = GetDiscountAmount(httpContext);
            
            var cartData = new
            {
                Items = cart,
                DiscountCode = discountCode,
                DiscountAmount = discountAmount,
                SavedAt = DateTime.Now
            };
            
            var cartJson = JsonSerializer.Serialize(cartData);
            // Lưu vào cookie với thời gian sống 30 ngày
            var options = new CookieOptions
            {
                Expires = DateTime.Now.AddDays(30),
                HttpOnly = false, // Cho phép JavaScript truy cập
                Secure = false // Đặt true nếu dùng HTTPS
            };
            httpContext.Response.Cookies.Append("SavedCart", cartJson, options);
        }

        public static void LoadCartFromStorage(HttpContext httpContext)
        {
            var cartJson = httpContext.Request.Cookies["SavedCart"];
            if (!string.IsNullOrEmpty(cartJson))
            {
                try
                {
                    var cartData = JsonSerializer.Deserialize<SavedCartData>(cartJson);
                    if (cartData != null && cartData.Items != null)
                    {
                        // Chỉ load nếu cart hiện tại rỗng
                        var currentCart = GetCart(httpContext);
                        if (currentCart.Count == 0)
                        {
                            SaveCart(httpContext, cartData.Items);
                            if (!string.IsNullOrEmpty(cartData.DiscountCode))
                            {
                                ApplyDiscountCode(httpContext, cartData.DiscountCode, cartData.DiscountAmount);
                            }
                        }
                    }
                }
                catch
                {
                    // Nếu có lỗi, xóa cookie cũ
                    httpContext.Response.Cookies.Delete("SavedCart");
                }
            }
        }

        public class SavedCartData
        {
            public List<CartItem> Items { get; set; } = new List<CartItem>();
            public string DiscountCode { get; set; } = string.Empty;
            public decimal DiscountAmount { get; set; } = 0;
            public DateTime SavedAt { get; set; }
        }
    }
}

