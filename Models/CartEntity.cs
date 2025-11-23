namespace SportsStore.Models
{
    /// <summary>
    /// Shopping cart entity model
    /// </summary>
    public class CartEntity
    {
        /// <summary>
        /// Cart ID
        /// </summary>
        public string CartId { get; set; } = string.Empty;

        /// <summary>
        /// User ID if logged in
        /// </summary>
        public long? UserId { get; set; }

        /// <summary>
        /// Cart items
        /// </summary>
        public List<CartItem> Items { get; set; } = new List<CartItem>();

        /// <summary>
        /// Cart total
        /// </summary>
        public decimal Total => Items.Sum(item => item.SubTotal);

        /// <summary>
        /// Total items count
        /// </summary>
        public int ItemsCount => Items.Sum(item => item.Quantity);

        /// <summary>
        /// Created date
        /// </summary>
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Last updated date
        /// </summary>
        public DateTime UpdatedDate { get; set; } = DateTime.Now;
    }
}