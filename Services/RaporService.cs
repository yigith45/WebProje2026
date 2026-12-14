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
    public Task<List<HizmetOzetDto>> HizmetOzetiAsync(DateTime? baslangic, DateTime? bitis)
    {
        var sorgu = _db.Randevular.Where(r => r.Durum != RandevuDurumu.Reddedildi);
        if (baslangic.HasValue) sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.Date);
        if (bitis.HasValue) sorgu = sorgu.Where(r => r.Baslangic < bitis.Value.Date.AddDays(1));

        return sorgu
            .GroupBy(r => new { r.HizmetId, r.Hizmet!.Ad })
            .Select(g => new HizmetOzetDto(
                g.Key.HizmetId, g.Key.Ad, g.Count(),
                g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)))
            .OrderByDescending(x => x.Ciro)
            .ToListAsync();
    }
}
