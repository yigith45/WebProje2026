using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;

namespace VetKlinik.Services;

public interface IRaporService
{
    Task<List<HizmetOzetDto>> HizmetOzetiAsync(DateTime? baslangic, DateTime? bitis);
}

public class RaporService : IRaporService
{
    private readonly ApplicationDbContext _db;
    public RaporService(ApplicationDbContext db) => _db = db;

    // Hizmet türüne göre randevu sayısı ve ciro.
    //  - Randevu sayısı: reddedilenler hariç tüm randevular
    //  - Ciro: yalnızca tamamlanan (hizmeti verilmiş) randevuların ücreti
    public async Task<List<HizmetOzetDto>> HizmetOzetiAsync(DateTime? baslangic, DateTime? bitis)
    {
        var sorgu = _db.Randevular.Where(r => r.Durum != RandevuDurumu.Reddedildi);
        if (baslangic.HasValue) sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.Date);
        if (bitis.HasValue) sorgu = sorgu.Where(r => r.Baslangic < bitis.Value.Date.AddDays(1));

        // Gruplama ve toplama SQL'de yapılır; sıralama ve DTO'ya çevirme bellekte (EF çeviri sorunlarını önler)
        var gruplar = await sorgu
            .GroupBy(r => r.HizmetId)
            .Select(g => new
            {
                HizmetId = g.Key,
                RandevuSayisi = g.Count(),
                Ciro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => (decimal?)r.Ucret) ?? 0m
            })
            .ToListAsync();

        var adlar = await _db.Hizmetler.ToDictionaryAsync(h => h.Id, h => h.Ad);

        return gruplar
            .Select(g => new HizmetOzetDto(g.HizmetId, adlar.GetValueOrDefault(g.HizmetId, "?"), g.RandevuSayisi, g.Ciro))
            .OrderByDescending(x => x.Ciro)
            .ThenBy(x => x.HizmetAdi)
            .ToList();
    }
}
