using SmartKeychain.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Singleton: satu state yang sama dipakai semua request selama aplikasi berjalan
builder.Services.AddSingleton<DashboardState>();

// Mengganti ekspresi secara acak di latar saat mode "Acak otomatis" aktif
builder.Services.AddHostedService<RandomExpressionService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Dashboard/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
