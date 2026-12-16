using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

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

    [Display(Name = "Fotoğraf (isteğe bağlı)")]
    public IFormFile? Fotograf { get; set; }

    public string? MevcutFotograf { get; set; }
}
