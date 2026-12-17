using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Services;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình dịch vụ MVC và kết nối CSDL MySQL
builder.Services.AddControllersWithViews();

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối 'DefaultConnection'.");

var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, serverVersion));

// Tách tên Cookie Auth và Antiforgery theo từng cổng để chạy nhiều tài khoản cùng lúc trên localhost
var urls = builder.Configuration["urls"] ?? "http://localhost:5050";
var firstUrl = urls.Split(';', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "http://localhost:5050";
var portSuffix = Uri.TryCreate(firstUrl.Replace("*", "localhost").Replace("+", "localhost"), UriKind.Absolute, out var parsedUri)
    ? parsedUri.Port.ToString()
    : "default";

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = $"QuanLyKho.Antiforgery.{portSuffix}";
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = $"QuanLyKho.Auth.{portSuffix}";
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

// Đăng ký các dịch vụ tầng nghiệp vụ (3-Tier)
builder.Services.AddSingleton<PasswordHasherService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<ReportService>();

var app = builder.Build();

// Tự động chạy Migration và nạp dữ liệu mẫu khi khởi động ứng dụng
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AppDbContext>();
        var passwordHasher = services.GetRequiredService<PasswordHasherService>();
        await DbInitializer.InitializeAsync(context, passwordHasher);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Không thể khởi tạo hoặc seed dữ liệu CSDL MySQL.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
