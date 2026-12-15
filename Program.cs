using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// 1) Veritabanı Bağlantısı (SQLite + Entity Framework Core)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=vetklinik.db";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// 2) ASP.NET Core Identity (Kullanıcı ve Rol Yönetimi)
// Not: Ödevde Admin şifresi "sau" olarak istendiği için varsayılan şifre kurallarını esnetiyoruz.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Giriş yapmamış veya yetkisi olmayan kullanıcıların yönlendirileceği sayfalar
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddHttpContextAccessor();

// 3) Ortak İş Kuralları Servis Katmanı (MVC, REST API ve MCP ortak kullanır)
builder.Services.AddScoped<IClinicCatalogService, ClinicCatalogService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// HTTP istek hattı (Middleware Pipeline)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// ÖNCE kimlik doğrulama (Kimsin?), SONRA yetkilendirme (Yetkin var mı?) çalışmalıdır!
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Uygulama başlarken bekleyen Migration'ları uygula ve zorunlu Admin + örnek verileri yükle
await DbSeeder.SeedAsync(app.Services);

app.Run();
