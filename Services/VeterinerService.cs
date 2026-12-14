using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IVeterinerService
{
    Task<List<Veteriner>> ListeAsync(string? uzmanlik = null, int? hizmetId = null);
    Task<Veteriner?> GetirAsync(int id);
}

public class VeterinerService : IVeterinerService
{
    private readonly ApplicationDbContext _db;
    public VeterinerService(ApplicationDbContext db) => _db = db;

    // İsteğe bağlı filtreler LINQ ile sorguya eklenir; sonuç tek SQL sorgusuyla alınır.
    public Task<List<Veteriner>> ListeAsync(string? uzmanlik = null, int? hizmetId = null)
    {
        var sorgu = _db.Veterinerler.Include(v => v.Uzmanliklar).Include(v => v.Hizmetler).AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad.Contains(uzmanlik)));
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        return sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
    }

    public Task<Veteriner?> GetirAsync(int id) =>
        _db.Veterinerler.Include(v => v.Uzmanliklar).Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
}
