using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    // Hayvanın sahibi (üye). Yetkilendirme bu alana bakılarak yapılır.
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur."), StringLength(60, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur."), StringLength(40, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Irk { get; set; }

    [DataType(DataType.Date), Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today;

    [Range(0.01, 500, ErrorMessage = "Kilo 0.01 ile 500 kg arasında olmalıdır.")]
    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public List<AsiKaydi> Asilar { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur."), StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date), Display(Name = "Yapıldığı Tarih")]
    public DateTime YapilmaTarihi { get; set; } = DateTime.Today;

    [DataType(DataType.Date), Display(Name = "Sonraki Doz")]
    public DateTime? SonrakiDozTarihi { get; set; }
}
