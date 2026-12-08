using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Identity kullanıcısını ad-soyad ile genişletiyoruz.
public class ApplicationUser : IdentityUser
{
    public string AdSoyad { get; set; } = string.Empty;
}

public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
