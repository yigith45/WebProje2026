using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/hayvanlar")]
public class HayvanlarApiController : ApiTemelController
{
    private readonly IEvcilHayvanService _hayvanlar;
    public HayvanlarApiController(IEvcilHayvanService hayvanlar) => _hayvanlar = hayvanlar;

    // GET api/hayvanlar : yalnızca erişim yetkisi olunan hayvanlar (üye = kendi hayvanları)
    [HttpGet]
    public async Task<ActionResult<List<HayvanDto>>> Liste()
    {
        var liste = await _hayvanlar.ListeAsync(Kullanici);
        return Ok(liste.Select(h => h.ToDto()).ToList());
    }

    // GET api/hayvanlar/3 : başkasının hayvanı için 404 döner
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HayvanDto>> Getir(int id)
    {
        var hayvan = await _hayvanlar.GetirAsync(id, Kullanici);
        return hayvan == null ? NotFound(new { hata = "Evcil hayvan bulunamadı." }) : Ok(hayvan.ToDto());
    }

    // GET api/hayvanlar/3/asilar : aşı geçmişi + yaklaşan + geciken dozlar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var hayvan = await _hayvanlar.GetirAsync(id, Kullanici);
        return hayvan == null ? NotFound(new { hata = "Evcil hayvan bulunamadı." }) : Ok(AsiTakvimi.Olustur(hayvan));
    }
}
