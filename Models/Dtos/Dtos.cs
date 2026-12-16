using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Dtos;

// API entity (veritabanı sınıfı) yerine bu DTO'ları döndürür: iç yapı dışarı sızmaz, gereksiz alan gitmez.

public class TokenIstekDto
{
    [Required(ErrorMessage = "{0} alanı zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "{0} alanı zorunludur.")] public string Sifre { get; set; } = string.Empty;
}

public record TokenYanitDto(string Token, DateTime Bitis, string[] Roller);

public record VeterinerDto(int Id, string AdSoyad, List<string> Uzmanliklar, List<string> Hizmetler);

public record UygunHekimDto(int VeterinerId, string AdSoyad, List<UygunSaatDto> Saatler);
public record UygunSaatDto(DateTime Baslangic, DateTime Bitis);

public record HayvanDto(int Id, string Ad, string Tur, string? Irk, DateTime DogumTarihi, decimal Kilo, string? SahipAdi);

public record AsiDto(int Id, string AsiAdi, DateTime YapilmaTarihi, DateTime? SonrakiDozTarihi);
public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan, List<AsiDto> Geciken);

public record RandevuDto(
    int Id, int EvcilHayvanId, string? HayvanAdi, string? HizmetAdi, string? VeterinerAdi,
    DateTime Baslangic, DateTime Bitis, int SureDakika, decimal Ucret, string Durum, string? MuayeneNotu);

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "evcilHayvanId gereklidir.")] public int EvcilHayvanId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "hizmetId gereklidir.")] public int HizmetId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "veterinerId gereklidir.")] public int VeterinerId { get; set; }
    [Required(ErrorMessage = "{0} alanı zorunludur.")] public DateTime? Baslangic { get; set; }
}

public record HizmetOzetDto(int HizmetId, string HizmetAdi, int RandevuSayisi, decimal Ciro);

// Entity -> DTO dönüşümleri tek yerde
public static class Eslestirme
{
    public static VeterinerDto ToDto(this Veteriner v) =>
        new(v.Id, v.AdSoyad, v.Uzmanliklar.Select(u => u.Ad).OrderBy(a => a).ToList(),
            v.Hizmetler.Select(h => h.Ad).OrderBy(a => a).ToList());

    public static HayvanDto ToDto(this EvcilHayvan h) =>
        new(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo, h.Sahip?.AdSoyad);

    public static AsiDto ToDto(this AsiKaydi a) => new(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi);

    public static RandevuDto ToDto(this Randevu r) =>
        new(r.Id, r.EvcilHayvanId, r.EvcilHayvan?.Ad, r.Hizmet?.Ad, r.Veteriner?.AdSoyad,
            r.Baslangic, r.Bitis, r.SureDakika, r.Ucret, r.Durum.ToString(), r.MuayeneNotu);
}
