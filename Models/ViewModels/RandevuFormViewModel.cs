using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels;

public class RandevuFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    // Aşağıdaki ikisi sayfadaki "uygun saat" düğmesine basılınca JavaScript ile doldurulur
    public int? VeterinerId { get; set; }
    public DateTime? Baslangic { get; set; }

    [DataType(DataType.Date)]
    public DateTime? Tarih { get; set; }

    public bool Duzenleme { get; set; }
    public string? HayvanAdi { get; set; }

    public List<EvcilHayvan> Hayvanlar { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
}

public class MuayeneNotuViewModel
{
    public int Id { get; set; }

    [StringLength(2000, ErrorMessage = "Not en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? Not { get; set; }

    public string? Ozet { get; set; }
}
