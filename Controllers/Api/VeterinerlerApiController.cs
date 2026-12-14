using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/veterinerler")]
public class VeterinerlerApiController : ApiTemelController
{
    private readonly IVeterinerService _veterinerler;
    private readonly IRandevuService _randevular;

    public VeterinerlerApiController(IVeterinerService veterinerler, IRandevuService randevular)
    {
        _veterinerler = veterinerler;
        _randevular = randevular;
    }

    // GET api/veterinerler?uzmanlik=cerrahi&hizmetId=2
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Liste([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
    {
        var liste = await _veterinerler.ListeAsync(uzmanlik, hizmetId);
        return Ok(liste.Select(v => v.ToDto()).ToList());
    }

    // GET api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var vet = await _veterinerler.GetirAsync(id);
        return vet == null ? NotFound(new { hata = "Veteriner bulunamadı." }) : Ok(vet.ToDto());
    }

    // GET api/veterinerler/musait?hizmetId=1&tarih=2026-12-21
    // Seçilen gün ve hizmet için boş saati olan hekimleri ve saatlerini döner.
    [HttpGet("musait")]
    public async Task<ActionResult<List<UygunHekimDto>>> Musait([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
    {
        if (tarih == default) return BadRequest(new { hata = "tarih parametresi gereklidir (yyyy-MM-dd)." });
        if (await _randevular.HizmetGetirAsync(hizmetId) == null)
            return NotFound(new { hata = "Hizmet bulunamadı." });

        var saatler = await _randevular.UygunSaatlerAsync(hizmetId, tarih);
        var sonuc = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
            .Select(g => new UygunHekimDto(g.Key.VeterinerId, g.Key.VeterinerAdSoyad,
                g.Select(s => new UygunSaatDto(s.Baslangic, s.Bitis)).ToList()))
            .ToList();
        return Ok(sonuc);
    }
}
