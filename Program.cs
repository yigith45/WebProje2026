using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VetKlinik.Data;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Bağlantı dizesi appsettings'ten gelir. Parolalı bağlantı kullanırsan User Secrets kullan, depoya koyma.
builder.Services.AddDbContext<ApplicationDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    // Ödevdeki admin şifresi "sau" olduğu için parola kuralları gevşetildi.
    o.Password.RequireDigit = false;
    o.Password.RequireLowercase = false;
    o.Password.RequireUppercase = false;
    o.Password.RequireNonAlphanumeric = false;
    o.Password.RequiredLength = 3;
    o.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddErrorDescriber<TurkceIdentityHatalari>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
});

// ---- JWT (REST API ve MCP için). MVC sayfaları cookie ile devam eder. ----
// İmzalama anahtarı depoya konmaz: User Secrets'tan ("Jwt:Key") okunur.
// Tanımlı değilse bu çalıştırma için rastgele bir anahtar üretilir (uygulama yeniden başlayınca eski token'lar geçersiz olur).
var jwtAnahtar = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtAnahtar) || jwtAnahtar.Length < 32)
{
    jwtAnahtar = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    Console.WriteLine("UYARI: Jwt:Key (en az 32 karakter) User Secrets'ta tanımlı değil; geçici anahtar üretildi.");
}
var jwt = new JwtAyarlari(
    jwtAnahtar,
    builder.Configuration["Jwt:Issuer"] ?? "VetKlinik",
    builder.Configuration["Jwt:Audience"] ?? "VetKlinikIstemcileri",
    int.TryParse(builder.Configuration["Jwt:SureDakika"], out var sure) ? sure : 120);
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<JwtTokenService>();

builder.Services.AddAuthentication()
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, o =>
    {
        o.MapInboundClaims = false; // "sub" ve "role" claim adları olduğu gibi kalsın
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true, IssuerSigningKey = jwt.Anahtar,
            ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name", RoleClaimType = "role"
        };
    });

// İş kuralları servis katmanında; MVC, API ve MCP aynı servisleri kullanır.
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IRaporService, RaporService>();

// ---- MCP sunucusu: yapay zekâ asistanları /mcp adresinden araçları çağırır ----
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)   // her istek bağımsız; kimlik her çağrıda JWT'den okunur
    .WithTools<VetKlinik.Mcp.VetMcpAraclari>();

builder.Services.AddControllersWithViews(options =>
{
    TurkceHataMesajlari.Uygula(options);                                      // Türkçe doğrulama mesajları
    options.ModelBinderProviders.Insert(0, new OndalikModelBinderProvider()); // 3,84 ve 3.84 aynı sayı olsun
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Sayı/tarih biçimleri (virgüllü ondalık, gg.AA.yyyy) için sunucu kültürü sabit olarak Türkçe
var trKultur = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trKultur),
    SupportedCultures = new List<CultureInfo> { trKultur },
    SupportedUICultures = new List<CultureInfo> { trKultur }
});
// Yüklenen hayvan fotoğrafları (wwwroot/uploads) çalışma anında eklendiği için gerekli
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllers(); // [Route("api/...")] ile tanımlı API uçları

// MCP ucu yetkilendirme ile korunur: geçerli bir JWT (Authorization: Bearer ...) gerekir.
app.MapMcp("/mcp").RequireAuthorization(p =>
    p.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme).RequireAuthenticatedUser());

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider, app.Configuration);
}

app.Run();
