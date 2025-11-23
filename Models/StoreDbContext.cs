using Microsoft.EntityFrameworkCore;
namespace SportsStore.Models
{
    public class StoreDbContext : DbContext
    {
        public StoreDbContext(DbContextOptions<StoreDbContext> options) : base(options) { }
        public DbSet<Product> Products => Set<Product>();
        
        // Payment & Shipping Models
        public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
        public DbSet<ShippingMethod> ShippingMethods => Set<ShippingMethod>();
        public DbSet<OrderTracking> OrderTrackings => Set<OrderTracking>();
        public DbSet<SavedPaymentMethod> SavedPaymentMethods => Set<SavedPaymentMethod>();
        public DbSet<DeliveryAddress> DeliveryAddresses => Set<DeliveryAddress>();
        public DbSet<PushNotification> PushNotifications => Set<PushNotification>();
        public DbSet<UserDeviceToken> UserDeviceTokens => Set<UserDeviceToken>();
    }
}
