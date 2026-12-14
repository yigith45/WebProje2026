using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public record UygunSaat(int VeterinerId, string VeterinerAdSoyad, DateTime Baslangic, DateTime Bitis);

public record RandevuIstegi(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic);

// İşlem sonucu: başarılıysa Randevu dolu, değilse Hata nedeni (kullanıcıya/yapay zekâya gösterilir).
// Yok = true ise kayıt bulunamadı ya da kullanıcının erişimi yok (controller 404 döner).
public record RandevuSonuc(bool Basarili, string? Hata, Randevu? Randevu = null, bool Yok = false)
{
    public static RandevuSonuc Ok(Randevu r) => new(true, null, r);
    public static RandevuSonuc Hatali(string mesaj) => new(false, mesaj);
    public static RandevuSonuc Bulunamadi(string mesaj) => new(false, mesaj, null, true);
}

public interface IRandevuService
{
    Task<List<Hizmet>> HizmetListesiAsync();
    Task<Hizmet?> HizmetGetirAsync(int id);
    Task<List<UygunSaat>> UygunSaatlerAsync(int hizmetId, DateTime tarih);
    Task<List<Randevu>> ListeAsync(Kullanici k);
    Task<Randevu?> GetirAsync(int id, Kullanici k);
    Task<RandevuSonuc> OlusturAsync(RandevuIstegi istek, Kullanici k);
    Task<RandevuSonuc> GuncelleAsync(int id, RandevuIstegi istek, Kullanici k);
    Task<RandevuSonuc> DurumDegistirAsync(int id, RandevuDurumu yeniDurum, Kullanici k);
    Task<RandevuSonuc> MuayeneNotuAsync(int id, string? not, Kullanici k);
    Task<RandevuSonuc> SilAsync(int id, Kullanici k);
}

public class RandevuService : IRandevuService
{
    private const int SlotDakika = 15; // uygun saatler 15 dakikalık aralıklarla önerilir

    private readonly ApplicationDbContext _db;
    private readonly IEvcilHayvanService _hayvanlar;

    public RandevuService(ApplicationDbContext db, IEvcilHayvanService hayvanlar)
    {
        _db = db;
        _hayvanlar = hayvanlar;
    }

    public Task<Hizmet?> HizmetGetirAsync(int id) => _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);

    public Task<List<Hizmet>> HizmetListesiAsync() => _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

    // ---------- Görünürlük kuralları (tek yer) ----------
    //  Admin: hepsi | Veteriner: kendi randevuları | Üye: kendi hayvanlarının randevuları
    private IQueryable<Randevu> Gorunur(Kullanici k)
    {
        IQueryable<Randevu> q = _db.Randevular;
        if (k.Admin) return q;
        if (k.Veteriner) return q.Where(r => r.Veteriner!.KullaniciId == k.Id);
        return q.Where(r => r.EvcilHayvan!.SahipId == k.Id);
    }

    private static bool SahipVeyaAdmin(Randevu r, Kullanici k) => k.Admin || r.EvcilHayvan?.SahipId == k.Id;
    private static bool HekimVeyaAdmin(Randevu r, Kullanici k) => k.Admin || (k.Veteriner && r.Veteriner?.KullaniciId == k.Id);

    private IQueryable<Randevu> Detayli(IQueryable<Randevu> q) =>
        q.Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
         .Include(r => r.Hizmet).Include(r => r.Veteriner);

    public Task<List<Randevu>> ListeAsync(Kullanici k) =>
        Detayli(Gorunur(k)).OrderByDescending(r => r.Baslangic).ToListAsync();

    public Task<Randevu?> GetirAsync(int id, Kullanici k) =>
        Detayli(Gorunur(k)).FirstOrDefaultAsync(r => r.Id == id);

    // ---------- Uygun saatler ----------
    // Seçilen hizmeti veren hekimlerin, seçilen gün için boş saatlerini döner.
    // Kurallar: klinik açık + hekim müsait + hizmet süresi sığıyor + başka randevuyla çakışmıyor + geçmişte değil.
    public async Task<List<UygunSaat>> UygunSaatlerAsync(int hizmetId, DateTime tarih)
    {
        var sonuc = new List<UygunSaat>();
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return sonuc;

        var gun = tarih.DayOfWeek;
        var gunBas = tarih.Date;
        var gunSon = gunBas.AddDays(1);
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

        var klinikSaatleri = await _db.KlinikCalismaSaatleri.Where(s => s.Gun == gun).ToListAsync();
        if (klinikSaatleri.Count == 0) return sonuc; // klinik o gün kapalı

        var hekimler = await _db.Veterinerler.Include(v => v.MusaitlikSaatleri)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId)).OrderBy(v => v.AdSoyad).ToListAsync();

        var doluRandevular = await _db.Randevular
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Baslangic >= gunBas && r.Baslangic < gunSon)
            .ToListAsync();

        foreach (var hekim in hekimler)
        foreach (var musait in hekim.MusaitlikSaatleri.Where(m => m.Gun == gun))
        foreach (var klinik in klinikSaatleri)
        {
            var aralikBas = musait.Baslangic > klinik.Acilis ? musait.Baslangic : klinik.Acilis;
            var aralikSon = musait.Bitis < klinik.Kapanis ? musait.Bitis : klinik.Kapanis;

            for (var t = aralikBas; t + sure <= aralikSon; t += TimeSpan.FromMinutes(SlotDakika))
            {
                var bas = gunBas + t;
                var bit = bas + sure;
                if (bas <= DateTime.Now) continue;
                if (doluRandevular.Any(r => r.VeterinerId == hekim.Id && r.Baslangic < bit && bas < r.Bitis)) continue;
                sonuc.Add(new UygunSaat(hekim.Id, hekim.AdSoyad, bas, bit));
            }
        }
        return sonuc.OrderBy(s => s.VeterinerAdSoyad).ThenBy(s => s.Baslangic).ToList();
    }

    // ---------- Oluştur / Güncelle ----------
    public async Task<RandevuSonuc> OlusturAsync(RandevuIstegi istek, Kullanici k)
    {
        if (!await _hayvanlar.HayvanSahibiMiAsync(istek.EvcilHayvanId, k))
            return RandevuSonuc.Bulunamadi("Evcil hayvan bulunamadı.");

        var (hizmet, hekim, hata) = await HizmetVeHekimAsync(istek.HizmetId, istek.VeterinerId);
        if (hata != null) return RandevuSonuc.Hatali(hata);

        hata = await UygunlukHatasiAsync(hizmet!, hekim!, istek.EvcilHayvanId, istek.Baslangic, null);
        if (hata != null) return RandevuSonuc.Hatali(hata);

        // Süre ve ücret randevu anında saklanır (hizmet fiyatı sonradan değişse de randevu etkilenmez)
        var randevu = new Randevu
        {
            EvcilHayvanId = istek.EvcilHayvanId, HizmetId = hizmet!.Id, VeterinerId = hekim!.Id,
            Baslangic = istek.Baslangic, SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    public async Task<RandevuSonuc> GuncelleAsync(int id, RandevuIstegi istek, Kullanici k)
    {
        var randevu = await GetirAsync(id, k);
        if (randevu == null || !SahipVeyaAdmin(randevu, k)) return RandevuSonuc.Bulunamadi("Randevu bulunamadı.");
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return RandevuSonuc.Hatali("Yalnızca 'Bekliyor' durumundaki randevular değiştirilebilir.");

        var (hizmet, hekim, hata) = await HizmetVeHekimAsync(istek.HizmetId, istek.VeterinerId);
        if (hata != null) return RandevuSonuc.Hatali(hata);

        hata = await UygunlukHatasiAsync(hizmet!, hekim!, randevu.EvcilHayvanId, istek.Baslangic, randevu.Id);
        if (hata != null) return RandevuSonuc.Hatali(hata);

        randevu.HizmetId = hizmet!.Id;
        randevu.VeterinerId = hekim!.Id;
        randevu.Baslangic = istek.Baslangic;
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        // Gezinme özellikleri de yeni değerlerle eşleşsin
        randevu.Hizmet = hizmet;
        randevu.Veteriner = hekim;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    // ---------- Onay / Ret / Muayene notu ----------
    public async Task<RandevuSonuc> DurumDegistirAsync(int id, RandevuDurumu yeniDurum, Kullanici k)
    {
        var randevu = await GetirAsync(id, k);
        if (randevu == null || !HekimVeyaAdmin(randevu, k)) return RandevuSonuc.Bulunamadi("Randevu bulunamadı.");

        if (yeniDurum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi))
            return RandevuSonuc.Hatali("Geçersiz durum.");
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return RandevuSonuc.Hatali("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    // Hekim, onaylanmış randevuyu muayene notuyla "Tamamlandı" yapar. Tamamlanmış randevunun notu düzenlenebilir.
    public async Task<RandevuSonuc> MuayeneNotuAsync(int id, string? not, Kullanici k)
    {
        var randevu = await GetirAsync(id, k);
        if (randevu == null || !HekimVeyaAdmin(randevu, k)) return RandevuSonuc.Bulunamadi("Randevu bulunamadı.");

        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return RandevuSonuc.Hatali("Muayene notu yalnızca onaylanmış randevulara girilebilir.");
        if (not != null && not.Length > 2000)
            return RandevuSonuc.Hatali("Muayene notu en fazla 2000 karakter olabilir.");

        randevu.MuayeneNotu = string.IsNullOrWhiteSpace(not) ? null : not.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    // Üye kendi randevusunu iptal (silme) edebilir; tamamlanmış randevu yalnızca admin tarafından silinebilir.
    public async Task<RandevuSonuc> SilAsync(int id, Kullanici k)
    {
        var randevu = await GetirAsync(id, k);
        if (randevu == null || !SahipVeyaAdmin(randevu, k)) return RandevuSonuc.Bulunamadi("Randevu bulunamadı.");
        if (!k.Admin && randevu.Durum == RandevuDurumu.Tamamlandi)
            return RandevuSonuc.Hatali("Tamamlanmış randevu silinemez.");

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return RandevuSonuc.Ok(randevu);
    }

    // ---------- Yardımcılar ----------
    private async Task<(Hizmet?, Veteriner?, string?)> HizmetVeHekimAsync(int hizmetId, int veterinerId)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return (null, null, "Hizmet bulunamadı.");
        var hekim = await _db.Veterinerler.Include(v => v.Hizmetler).Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim == null) return (null, null, "Veteriner bulunamadı.");
        return (hizmet, hekim, null);
    }

    // Randevunun uygun olup olmadığını denetler; uygun değilse NEDENİ döner (null = uygun).
    // Hizmet süresi çakışma hesabına dahildir.
    private async Task<string?> UygunlukHatasiAsync(Hizmet hizmet, Veteriner hekim, int hayvanId, DateTime baslangic, int? haricRandevuId)
    {
        if (!hekim.Hizmetler.Any(h => h.Id == hizmet.Id))
            return $"{hekim.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor.";
        if (baslangic <= DateTime.Now)
            return "Geçmiş bir zamana randevu alınamaz.";

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return "Randevu aynı gün içinde bitmelidir.";

        var gun = baslangic.DayOfWeek;
        var bt = baslangic.TimeOfDay;
        var et = bitis.TimeOfDay;

        var klinikSaatleri = await _db.KlinikCalismaSaatleri.Where(s => s.Gun == gun).ToListAsync();
        if (!klinikSaatleri.Any(s => s.Acilis <= bt && s.Kapanis >= et))
            return $"Klinik {baslangic:HH:mm}-{bitis:HH:mm} aralığında kapalı.";

        if (!hekim.MusaitlikSaatleri.Any(m => m.Gun == gun && m.Baslangic <= bt && m.Bitis >= et))
            return $"{hekim.AdSoyad} {baslangic:HH:mm}-{bitis:HH:mm} aralığında müsait değil.";

        var gunBas = baslangic.Date;
        var gunSon = gunBas.AddDays(1);
        var haric = haricRandevuId ?? 0;
        var digerleri = await _db.Randevular
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Id != haric
                        && r.Baslangic >= gunBas && r.Baslangic < gunSon
                        && (r.VeterinerId == hekim.Id || r.EvcilHayvanId == hayvanId))
            .ToListAsync();

        foreach (var r in digerleri.Where(r => r.Baslangic < bitis && baslangic < r.Bitis))
        {
            if (r.VeterinerId == hekim.Id)
                return $"{hekim.AdSoyad} bu saatte dolu ({r.Baslangic:HH:mm}-{r.Bitis:HH:mm} arasında başka bir randevusu var).";
            return $"Bu evcil hayvanın aynı saatte başka bir randevusu var ({r.Baslangic:HH:mm}-{r.Bitis:HH:mm}).";
        }
        return null;
    }
}
