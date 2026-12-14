using VetKlinik.Models;
using VetKlinik.Models.Dtos;

namespace VetKlinik.Services;

// Bir hayvanın aşı geçmişini, yaklaşan ve geciken dozlarını hesaplar.
// REST API ve MCP aracı (asi_takvimi) aynı hesabı kullanır.
public static class AsiTakvimi
{
    public static AsiTakvimiDto Olustur(EvcilHayvan hayvan, DateTime? simdi = null)
    {
        var bugun = (simdi ?? DateTime.Today).Date;
        var asilar = hayvan.Asilar;

        // Aynı aşının daha sonra tekrar yapıldığı kayıtlar "güncel" sayılmaz (doz tamamlanmış demektir)
        bool Guncel(AsiKaydi a) => !asilar.Any(b =>
            b.Id != a.Id &&
            string.Equals(b.AsiAdi, a.AsiAdi, StringComparison.OrdinalIgnoreCase) &&
            b.YapilmaTarihi > a.YapilmaTarihi);

        var gecmis = asilar.OrderByDescending(a => a.YapilmaTarihi).Select(a => a.ToDto()).ToList();
        var yaklasan = asilar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun && Guncel(a))
            .OrderBy(a => a.SonrakiDozTarihi).Select(a => a.ToDto()).ToList();
        var geciken = asilar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date < bugun && Guncel(a))
            .OrderBy(a => a.SonrakiDozTarihi).Select(a => a.ToDto()).ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan, geciken);
    }
}
