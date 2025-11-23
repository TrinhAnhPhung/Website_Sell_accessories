using System;

namespace SportsStore.Models
{
    public class CartItem
    {
        public long ProductID { get; set; }
        public string Name { get; set; }
        public string SKU { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public decimal SubTotal => Price * Quantity;
    }
}

