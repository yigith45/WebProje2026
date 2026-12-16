using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Uzmanlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur."), StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    public List<Veteriner> Veterinerler { get; set; } = new();
}

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Bu veterinerin giriş yaptığı Identity kullanıcısı
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    public List<Uzmanlik> Uzmanliklar { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}

// Hekimin haftanın belirli günündeki müsait olduğu aralık
public class MusaitlikSaati
{
    public int Id { get; set; }
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeSpan Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeSpan Bitis { get; set; }
}
