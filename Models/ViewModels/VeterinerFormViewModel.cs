using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Yalnızca yeni veteriner eklerken kullanılır: hekimin giriş hesabı
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string? Email { get; set; }

    [DataType(DataType.Password), Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    public List<int> UzmanlikIds { get; set; } = new();
    public List<int> HizmetIds { get; set; } = new();

    public List<Uzmanlik> TumUzmanliklar { get; set; } = new();
    public List<Hizmet> TumHizmetler { get; set; } = new();
}
