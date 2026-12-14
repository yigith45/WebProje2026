using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class JwtAyarlari
{
    public JwtAyarlari(string anahtar, string issuer, string audience, int sureDakika)
    {
        Anahtar = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(anahtar));
        Issuer = issuer;
        Audience = audience;
        SureDakika = sureDakika;
    }

    public SymmetricSecurityKey Anahtar { get; }
    public string Issuer { get; }
    public string Audience { get; }
    public int SureDakika { get; }
}

public class JwtTokenService
{
    private readonly JwtAyarlari _ayar;
    public JwtTokenService(JwtAyarlari ayar) => _ayar = ayar;

    // Token içinde kullanıcı id'si ("sub") ve rolleri ("role") bulunur.
    public (string Token, DateTime Bitis) Uret(ApplicationUser kullanici, IEnumerable<string> roller)
    {
        var bitis = DateTime.UtcNow.AddMinutes(_ayar.SureDakika);
        var claims = new List<Claim>
        {
            new("sub", kullanici.Id),
            new("name", kullanici.Email ?? kullanici.UserName ?? string.Empty)
        };
        claims.AddRange(roller.Select(r => new Claim("role", r)));

        var tanim = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = bitis,
            Issuer = _ayar.Issuer,
            Audience = _ayar.Audience,
            SigningCredentials = new SigningCredentials(_ayar.Anahtar, SecurityAlgorithms.HmacSha256)
        };
        return (new JsonWebTokenHandler().CreateToken(tanim), bitis);
    }
}
