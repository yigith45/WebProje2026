using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IEvcilHayvanService
{
    Task<List<EvcilHayvan>> ListeAsync(Kullanici k);
    Task<EvcilHayvan?> GetirAsync(int id, Kullanici k);
    // Kullanıcının erişebildiği hayvanlar arasında ada göre arar (aşılarıyla birlikte)
    Task<List<EvcilHayvan>> AdlaAraAsync(string ad, Kullanici k);
    Task<EvcilHayvan> EkleAsync(EvcilHayvan hayvan, Kullanici k);
    Task<bool> GuncelleAsync(EvcilHayvan form, Kullanici k);
    Task<bool> SilAsync(int id, Kullanici k);
    // Hayvanın sahibi mi (veya admin mi)? Randevu servisi bu kuralı buradan kullanır.
    Task<bool> HayvanSahibiMiAsync(int id, Kullanici k);

    Task<AsiKaydi?> AsiGetirAsync(int asiId, Kullanici k);
    Task<bool> AsiEkleAsync(AsiKaydi asi, Kullanici k);
    Task<bool> AsiGuncelleAsync(AsiKaydi form, Kullanici k);
    Task<bool> AsiSilAsync(int asiId, Kullanici k);
}

public class EvcilHayvanService : IEvcilHayvanService
{
    private readonly ApplicationDbContext _db;
    public EvcilHayvanService(ApplicationDbContext db) => _db = db;

    // ERİŞİM KURALI (tek yer):
    //  - Admin: tüm hayvanlar
    //  - Veteriner: kendisiyle randevusu olan hayvanlar
    //  - Üye: yalnızca kendi hayvanları
    private IQueryable<EvcilHayvan> Erisilebilir(Kullanici k)
    {
        IQueryable<EvcilHayvan> sorgu = _db.EvcilHayvanlar;
        if (k.Admin) return sorgu;
        if (k.Veteriner)
            return sorgu.Where(e => e.Randevular.Any(r => r.Veteriner!.KullaniciId == k.Id));
        return sorgu.Where(e => e.SahipId == k.Id);
    }

    // Hayvanı değiştirme/silme: yalnızca sahibi veya admin
    private IQueryable<EvcilHayvan> Duzenlenebilir(Kullanici k) =>
        k.Admin ? _db.EvcilHayvanlar : _db.EvcilHayvanlar.Where(e => e.SahipId == k.Id);

    public Task<List<EvcilHayvan>> ListeAsync(Kullanici k) =>
        Erisilebilir(k).Include(e => e.Sahip).OrderBy(e => e.Ad).ToListAsync();

    public Task<EvcilHayvan?> GetirAsync(int id, Kullanici k) =>
        Erisilebilir(k)
            .Include(e => e.Sahip)
            .Include(e => e.Asilar)
            .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(e => e.Id == id);

    public Task<List<EvcilHayvan>> AdlaAraAsync(string ad, Kullanici k)
    {
        ad = (ad ?? string.Empty).Trim();
        return Erisilebilir(k).Include(e => e.Sahip).Include(e => e.Asilar)
            .Where(e => e.Ad.Contains(ad)).OrderBy(e => e.Ad).ToListAsync();
    }

    public async Task<EvcilHayvan> EkleAsync(EvcilHayvan hayvan, Kullanici k)
    {
        hayvan.SahipId = k.Id; // sahip her zaman giriş yapan kullanıcıdır, formdan alınmaz
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return hayvan;
    }

    public async Task<bool> GuncelleAsync(EvcilHayvan form, Kullanici k)
    {
        var hayvan = await Duzenlenebilir(k).FirstOrDefaultAsync(e => e.Id == form.Id);
        if (hayvan == null) return false;

        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;
        if (form.FotografYolu != null) hayvan.FotografYolu = form.FotografYolu;
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<bool> HayvanSahibiMiAsync(int id, Kullanici k) =>
        Duzenlenebilir(k).AnyAsync(e => e.Id == id);

    public async Task<bool> SilAsync(int id, Kullanici k)
    {
        var hayvan = await Duzenlenebilir(k).FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null) return false;
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        return true;
    }

    // ---- Aşı kayıtları: hayvana erişimi olan kullanıcı yönetebilir (sahip, admin, hekim) ----

    public async Task<AsiKaydi?> AsiGetirAsync(int asiId, Kullanici k)
    {
        var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == asiId);
        if (asi == null) return null;
        return await Erisilebilir(k).AnyAsync(e => e.Id == asi.EvcilHayvanId) ? asi : null;
    }

    public async Task<bool> AsiEkleAsync(AsiKaydi asi, Kullanici k)
    {
        if (!await Erisilebilir(k).AnyAsync(e => e.Id == asi.EvcilHayvanId)) return false;
        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AsiGuncelleAsync(AsiKaydi form, Kullanici k)
    {
        var asi = await AsiGetirAsync(form.Id, k);
        if (asi == null) return false;
        asi.AsiAdi = form.AsiAdi;
        asi.YapilmaTarihi = form.YapilmaTarihi;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AsiSilAsync(int asiId, Kullanici k)
    {
        var asi = await AsiGetirAsync(asiId, k);
        if (asi == null) return false;
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
        return true;
    }
}
