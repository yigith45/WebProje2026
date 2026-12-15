using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar.
// MVC sayfaları ve REST API ile AYNI servis katmanını kullanır: iş kuralları (çakışma, yetki) tek yerde kalır.
// Her çağrı JWT ile doğrulanmış kullanıcı adına yapılır; araçlar yalnızca o kullanıcının erişebildiği veriyi döndürür.
[McpServerToolType]
public class VetMcpAraclari
{
    private static readonly JsonSerializerOptions JsonAyar = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Türkçe karakterler bozulmasın
    };

    private readonly IRandevuService _randevular;
    private readonly IEvcilHayvanService _hayvanlar;
    private readonly IHttpContextAccessor _http;

    public VetMcpAraclari(IRandevuService randevular, IEvcilHayvanService hayvanlar, IHttpContextAccessor http)
    {
        _randevular = randevular;
        _hayvanlar = hayvanlar;
        _http = http;
    }

    private Kullanici Kullanici =>
        _http.HttpContext?.User.ToKullanici()
        ?? throw new InvalidOperationException("Kimliği doğrulanmış kullanıcı bulunamadı.");

    private static string Json(object o) => JsonSerializer.Serialize(o, JsonAyar);

    // ---------- 1) Hizmetleri listele (okuma) ----------
    [McpServerTool(Name = "hizmetleri_listele"),
     Description("Kliniğin sunduğu hizmetleri (id, ad, süre dakika, ücret) listeler. Diğer araçlar için gereken hizmetId buradan alınır.")]
    public async Task<string> HizmetleriListele()
    {
        var liste = await _randevular.HizmetListesiAsync();
        return Json(liste.Select(h => new { h.Id, h.Ad, sureDakika = h.SureDakika, ucret = h.Ucret }));
    }

    // ---------- 2) Uygun saatler (okuma) ----------
    [McpServerTool(Name = "uygun_saatler"),
     Description("Verilen gün ve hizmet için boş olan veteriner hekimleri ve randevu başlangıç saatlerini listeler. Hekimin müsaitliği, klinik saatleri, hizmet süresi ve mevcut randevular dikkate alınır.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin id'si (hizmetleri_listele aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
    {
        if (!DateTime.TryParse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Hata: Tarih anlaşılamadı. yyyy-MM-dd biçiminde yazın (örnek: 2026-12-21).";

        var hizmet = await _randevular.HizmetGetirAsync(hizmetId);
        if (hizmet == null) return "Hata: Bu id'ye sahip bir hizmet yok. Önce hizmetleri_listele aracını kullanın.";

        var saatler = await _randevular.UygunSaatlerAsync(hizmetId, gun);
        if (saatler.Count == 0)
            return $"{gun:dd.MM.yyyy} günü '{hizmet.Ad}' için uygun saat yok (klinik kapalı, hekim müsait değil veya tüm saatler dolu). Başka bir gün deneyin.";

        var hekimler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
            .Select(g => new
            {
                veterinerId = g.Key.VeterinerId,
                veteriner = g.Key.VeterinerAdSoyad,
                baslangicSaatleri = g.Select(s => s.Baslangic.ToString("yyyy-MM-ddTHH:mm")).ToList()
            });
        return Json(new { hizmet = hizmet.Ad, sureDakika = hizmet.SureDakika, tarih = gun.ToString("yyyy-MM-dd"), hekimler });
    }

    // ---------- 3) Aşı takvimi (okuma, kullanıcıya özel) ----------
    [McpServerTool(Name = "asi_takvimi"),
     Description("Kullanıcının erişebildiği bir evcil hayvanın geçmiş aşılarını, yaklaşan ve geciken aşı dozlarını döner. Örnek soru: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<string> AsiTakvimiGetir(
        [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        var (hayvan, hata) = await HayvanBul(hayvanAdi);
        if (hayvan == null) return hata!;

        var takvim = AsiTakvimi.Olustur(hayvan);
        return Json(new
        {
            hayvan = hayvan.Ad,
            yaklasanAsilar = takvim.Yaklasan,
            gecikenAsilar = takvim.Geciken,
            gecmisAsilar = takvim.Gecmis
        });
    }

    // ---------- 4) Randevu oluştur (YAZAN araç) ----------
    [McpServerTool(Name = "randevu_olustur"),
     Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur (veteriner veya admin onaylar). Çakışma ya da uygunsuzluk varsa nedenini açıklar. Önce uygun_saatler ile boş bir saat bulun.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmetin id'si")] int hizmetId,
        [Description("Veteriner hekimin id'si (uygun_saatler çıktısındaki veterinerId)")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-ddTHH:mm biçiminde. Örnek: 2026-12-21T10:00")] string baslangic)
    {
        if (!DateTime.TryParse(baslangic, CultureInfo.InvariantCulture, DateTimeStyles.None, out var bas))
            return "Hata: Başlangıç zamanı anlaşılamadı. yyyy-MM-ddTHH:mm biçiminde yazın (örnek: 2026-12-21T10:00).";

        var (hayvan, hata) = await HayvanBul(hayvanAdi);
        if (hayvan == null) return hata!;

        var k = Kullanici;
        var sonuc = await _randevular.OlusturAsync(new RandevuIstegi(hayvan.Id, hizmetId, veterinerId, bas), k);
        if (!sonuc.Basarili)
            return $"Randevu oluşturulamadı: {sonuc.Hata}";

        var randevu = await _randevular.GetirAsync(sonuc.Randevu!.Id, k);
        return Json(new { mesaj = "Randevu oluşturuldu, onay bekliyor.", randevu = randevu!.ToDto() });
    }

    // ---------- 5) Randevularım (okuma, kullanıcıya özel) ----------
    [McpServerTool(Name = "randevularim"),
     Description("Kullanıcının görebildiği randevuları (tarih, hayvan, hizmet, hekim, ücret, durum) listeler.")]
    public async Task<string> Randevularim()
    {
        var liste = await _randevular.ListeAsync(Kullanici);
        if (liste.Count == 0) return "Kayıtlı randevu bulunmuyor.";
        return Json(liste.Select(r => r.ToDto()));
    }

    // Kullanıcının erişebildiği hayvanlar arasından ada göre tek bir hayvan bulur
    private async Task<(Models.EvcilHayvan?, string?)> HayvanBul(string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi)) return (null, "Hata: Evcil hayvanın adını belirtin.");

        var adaylar = await _hayvanlar.AdlaAraAsync(hayvanAdi, Kullanici);
        var tam = adaylar.Where(h => string.Equals(h.Ad, hayvanAdi.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (tam.Count > 0) adaylar = tam;

        if (adaylar.Count == 0)
            return (null, $"'{hayvanAdi}' adında erişebildiğiniz bir evcil hayvan bulunamadı.");
        if (adaylar.Count > 1)
            return (null, "Birden fazla hayvan eşleşti: " + string.Join(", ", adaylar.Select(h => $"{h.Ad} ({h.Tur})")) + ". Lütfen tam adı yazın.");
        return (adaylar[0], null);
    }
}
