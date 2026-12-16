using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur."), StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon giriniz."), StringLength(20, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Telefon { get; set; }

    public List<KlinikCalismaSaati> CalismaSaatleri { get; set; } = new();
}

public class KlinikCalismaSaati
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    public TimeSpan Acilis { get; set; }

    [Display(Name = "Kapanış")]
    public TimeSpan Kapanis { get; set; }
}
