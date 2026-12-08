using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider sp, IConfiguration config)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));

        // Admin: ödevde istenen bilgiler. E-posta appsettings'ten okunur (öğrenci numaranı oraya yaz).
        var adminEmail = config["Seed:AdminEmail"] ?? "ogrencinumarasi@sakarya.edu.tr";
        var adminSifre = config["Seed:AdminPassword"] ?? "sau";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail, Email = adminEmail,
                AdSoyad = "Sistem Yöneticisi", EmailConfirmed = true
            };
            var sonuc = await userManager.CreateAsync(admin, adminSifre);
            if (sonuc.Succeeded) await userManager.AddToRoleAsync(admin, Roller.Admin);
        }

        if (!await db.Klinikler.AnyAsync())
        {
            var klinik = new Klinik { Ad = "Sakarya Veteriner Kliniği", Adres = "Serdivan, Sakarya", Telefon = "02640000000" };
            for (var g = DayOfWeek.Monday; g <= DayOfWeek.Saturday; g++)
                klinik.CalismaSaatleri.Add(new KlinikCalismaSaati
                {
                    Gun = g, Acilis = TimeSpan.FromHours(9),
                    Kapanis = g == DayOfWeek.Saturday ? TimeSpan.FromHours(14) : TimeSpan.FromHours(18)
                });
            db.Klinikler.Add(klinik);
        }

        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Muayene", SureDakika = 30, Ucret = 500 },
                new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 350 },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3000 },
                new Hizmet { Ad = "Diş Temizliği", SureDakika = 45, Ucret = 1200 },
                new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 700 });
        }

        if (!await db.Uzmanliklar.AnyAsync())
        {
            db.Uzmanliklar.AddRange(
                new Uzmanlik { Ad = "Küçük Hayvan" }, new Uzmanlik { Ad = "Egzotik Hayvan" },
                new Uzmanlik { Ad = "Cerrahi" }, new Uzmanlik { Ad = "Dermatoloji" });
        }

        await db.SaveChangesAsync();
    }
}
