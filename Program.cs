using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore; // Add this for UseSqlServer and DbContext
using SportsStore.Models;
using System;

// Move builder declaration before using it
var builder = WebApplication.CreateBuilder(args);

// Ensure AppDbContext is defined and imported
// using YourNamespace.Data; // Uncomment and replace with actual namespace if needed

builder.Services.AddDbContext<DB_Entities>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("QL_PhuKien")));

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