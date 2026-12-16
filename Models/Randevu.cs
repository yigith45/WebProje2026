using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3
}

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Tarih/Saat")]
    public DateTime Baslangic { get; set; }

    // Randevu anındaki süre ve ücret saklanır; hizmet fiyatı sonradan değişse de randevu etkilenmez.
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir."), Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
}
