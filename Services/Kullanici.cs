using System.Security.Claims;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Servis katmanına giren kullanıcının kimliği ve rolleri.
// MVC, REST API ve MCP aynı servisleri bu bilgiyle çağırır; erişim kuralları tek yerde uygulanır.
public record Kullanici(string Id, bool Admin, bool Veteriner);

public static class KullaniciExtensions
{
    public static Kullanici ToKullanici(this ClaimsPrincipal p) =>
        new(p.FindFirstValue(ClaimTypes.NameIdentifier) ?? p.FindFirstValue("sub")
                ?? throw new InvalidOperationException("Kullanıcı kimliği bulunamadı."),
            p.IsInRole(Roller.Admin),
            p.IsInRole(Roller.Veteriner));
}
