using PLPSOFT.ERP.SaaS.Modules.Finance.Application;
using PLPSOFT.ERP.SaaS.Modules.Finance.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ── 1. MVC ──────────────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();

// ── 2. Lấy connection string từ appsettings.json ────────────────────────────
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

// ── 3. Đăng ký Infrastructure layer (Repositories) ──────────────────────────
//    Hàm này nằm trong Infrastructure/DependencyInjection.cs
builder.Services.AddFinanceInfrastructure(connectionString);

// ── 4. Đăng ký Application layer (Services) ─────────────────────────────────
//    Hàm này nằm trong Application/DependencyInjection.cs
builder.Services.AddFinanceApplication();

// ────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── 5. Middleware pipeline ───────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

// ── 6. Route cho Areas (Finance area của Module 7) ───────────────────────────
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// ── 7. Route mặc định ────────────────────────────────────────────────────────
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Tự động chuyển hướng trang chủ sang báo cáo công nợ
app.MapGet("/", context => {
    context.Response.Redirect("/Finance/InvoiceDebts");
    return Task.CompletedTask;
});

app.Run();
