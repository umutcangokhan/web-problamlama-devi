using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Security;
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

// MCP ve harici API istemcileri için kişisel Bearer Anahtarı (McpApiKey) kimlik doğrulama şeması
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpApiKeyAuthHandler>(McpApiKeyAuthHandler.SchemeName, _ => { });

// Giriş yapmamış veya yetkisi olmayan kullanıcıların yönlendirileceği sayfalar
// Not: Bearer / X-Api-Key başlığı geldiğinde otomatik McpApiKey şemasına yönlendirilir;
// /api ve /mcp uçlarında HTML yönlendirmesi (302) yerine standart REST 401/403 HTTP durum kodları döndürülür.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ForwardDefaultSelector = ctx =>
    {
        var authHeader = ctx.Request.Headers.Authorization.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(authHeader) &&
            authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return McpApiKeyAuthHandler.SchemeName;
        }
        if (ctx.Request.Headers.ContainsKey("X-Api-Key"))
        {
            return McpApiKeyAuthHandler.SchemeName;
        }
        return null;
    };
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddHttpContextAccessor();

// 3) Ortak İş Kuralları Servis Katmanı (MVC, REST API ve MCP ortak kullanır)
builder.Services.AddScoped<IClinicCatalogService, ClinicCatalogService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

// 4) Yapay Zekâ Entegrasyonu - MCP (Model Context Protocol) Sunucusu
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<VetKlinikMcpTools>();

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

// Yetkilendirme ile korunan MCP Sunucu Ucu (/mcp)
app.MapMcp("/mcp").RequireAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Uygulama başlarken bekleyen Migration'ları uygula ve zorunlu Admin + örnek verileri yükle
await DbSeeder.SeedAsync(app.Services);

app.Run();
