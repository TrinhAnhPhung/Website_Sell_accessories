using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore; // Add this for UseSqlServer and DbContext
using SportsStore.Models;
using SportsStore.Services;
using SportsStore.Services.Interfaces;
using SportsStore.Services.PaymentProcessors;
using SportsStore.Services.Commands;
using SportsStore.Services.Commands.Orders;
using System;
using System.IO;

// Load .env file
var envFilePath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envFilePath))
{
    var envVars = File.ReadAllLines(envFilePath);
    foreach (var envVar in envVars)
    {
        if (string.IsNullOrWhiteSpace(envVar) || envVar.StartsWith("#"))
            continue;

        var parts = envVar.Split('=', 2);
        if (parts.Length == 2)
        {
            Environment.SetEnvironmentVariable(parts[0], parts[1]);
        }
    }
}
    
// Ensure content/web root exist before creating the builder
var contentRoot = Directory.GetCurrentDirectory();
var webRoot = Path.Combine(contentRoot, "wwwroot");

// Create the folder if it's missing to prevent PhysicalFileProvider from throwing
if (!Directory.Exists(webRoot))
{
    Directory.CreateDirectory(webRoot);
}

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    ContentRootPath = contentRoot,
    WebRootPath = webRoot,
    Args = args
});

// Add Cloudinary configuration
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Cloudinary:CloudName"] = Environment.GetEnvironmentVariable("CLOUDINARY_CLOUD_NAME"),
    ["Cloudinary:ApiKey"] = Environment.GetEnvironmentVariable("CLOUDINARY_API_KEY"),
    ["Cloudinary:ApiSecret"] = Environment.GetEnvironmentVariable("CLOUDINARY_API_SECRET")
});

// Ensure AppDbContext is defined and imported
// using YourNamespace.Data; // Uncomment and replace with actual namespace if needed

builder.Services.AddDbContext<DB_Entities>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("QL_PhuKien")));

// Dùng để xử lý products
builder.Services.AddDbContext<StoreDbContext>(opts => {
    opts.UseSqlServer(
        builder.Configuration.GetConnectionString("QL_PhuKien")
    );
});

builder.Services.AddScoped<IStoreRepository, EFStoreRepository>();
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

// Proxy Pattern: Đăng ký LoginService
// RealLoginService là Real Subject, LoginProxyService là Proxy
builder.Services.AddScoped<RealLoginService>();
builder.Services.AddScoped<ILoginService, LoginProxyService>();

// Factory Pattern: Đăng ký Payment Processors
builder.Services.AddScoped<CodPaymentProcessor>();
builder.Services.AddScoped<BankCardPaymentProcessor>();
builder.Services.AddScoped<EWalletPaymentProcessor>();
builder.Services.AddScoped<InternetBankingPaymentProcessor>();
builder.Services.AddScoped<QRCodePaymentProcessor>();
builder.Services.AddScoped<PaymentProcessorFactory>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
builder.Services.AddScoped<ICommandHandler<UpdateOrderStatusCommand, CommandResult>, UpdateOrderStatusCommandHandler>();
builder.Services.AddScoped<ICommandHandler<CancelOrderCommand, CommandResult>, CancelOrderCommandHandler>();
builder.Services.AddScoped<ICommandHandler<RefundOrderCommand, CommandResult>, RefundOrderCommandHandler>();
builder.Services.AddScoped<IOrderStateService, OrderStateService>();

// Thêm các services mới cho hệ thống thanh toán & vận chuyển
builder.Services.AddScoped<IShippingService, ShippingService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IGoogleMapsService, GoogleMapsService>();
// builder.Services.AddScoped<ITrackingSimulatorService, TrackingSimulatorService>();
builder.Services.AddScoped<IAddressService, AddressService>();

// Thêm HttpClient cho các external API calls
builder.Services.AddHttpClient<IAddressService, AddressService>();

// Tạm thời comment background service cho đến khi database được setup đầy đủ
builder.Services.AddHostedService<NotificationBackgroundService>();

// Thêm configuration cho external services
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["GoogleMaps:ApiKey"] = Environment.GetEnvironmentVariable("GOOGLE_MAPS_API_KEY") ?? "",
    ["PaymentEncryptionKey"] = Environment.GetEnvironmentVariable("PAYMENT_ENCRYPTION_KEY") ?? "MojiGiftStore2024SecureKey123456",
    ["WebPush:PublicKey"] = Environment.GetEnvironmentVariable("VAPID_PUBLIC_KEY") ?? "",
    ["WebPush:PrivateKey"] = Environment.GetEnvironmentVariable("VAPID_PRIVATE_KEY") ?? "",
    ["BaseUrl"] = Environment.GetEnvironmentVariable("BASE_URL") ?? "https://localhost:5000"
});

builder.Services.AddControllersWithViews();
// BẮT BUỘC cho Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
// (không bắt buộc nhưng tiện nếu inject trong View)
builder.Services.AddHttpContextAccessor();
var app = builder.Build();

//app.MapGet("/", () => "Hello World!");

app.UseStaticFiles();
app.UseRouting();

app.UseSession(); // <-- phải có, và nằm trước MapControllerRoute
SeedData.EnsurePopulated(app);
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // Define your DbSets here, e.g.:
    // public DbSet<Product> Products { get; set; }
}
