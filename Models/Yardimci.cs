using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.Models;

public static class Yardimci
{
    private static readonly string[] GunAdlari =
        { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };

    public static string GunAdi(this DayOfWeek gun) => GunAdlari[(int)gun];

    // Pazartesi'den başlayan gün listesi (açılır liste için)
    public static SelectList GunListesi(DayOfWeek? secili = null)
    {
        var gunler = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };
        return new SelectList(gunler.Select(g => new { Deger = (int)g, Metin = g.GunAdi() }),
            "Deger", "Metin", secili.HasValue ? (int)secili.Value : null);
    }

    public static string SaatMetni(this TimeSpan t) => t.ToString(@"hh\:mm");
}
