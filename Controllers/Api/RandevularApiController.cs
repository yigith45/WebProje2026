using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/randevular")]
public class RandevularApiController : ApiTemelController
{
    private readonly IRandevuService _randevular;
    public RandevularApiController(IRandevuService randevular) => _randevular = randevular;

    // GET api/randevular : kullanıcının görebildiği randevular
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Liste()
    {
        var liste = await _randevular.ListeAsync(Kullanici);
        return Ok(liste.Select(r => r.ToDto()).ToList());
    }

    // GET api/randevular/7
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await _randevular.GetirAsync(id, Kullanici);
        return r == null ? NotFound(new { hata = "Randevu bulunamadı." }) : Ok(r.ToDto());
    }

    // POST api/randevular : "Bekliyor" durumunda randevu oluşturur. 201 / 400 / 404
    [HttpPost]
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        var sonuc = await _randevular.OlusturAsync(
            new RandevuIstegi(istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic!.Value), Kullanici);

        if (sonuc.Yok) return NotFound(new { hata = sonuc.Hata });
        if (!sonuc.Basarili) return BadRequest(new { hata = sonuc.Hata }); // çakışma nedeni burada açıklanır

        var olusan = await _randevular.GetirAsync(sonuc.Randevu!.Id, Kullanici);
        return CreatedAtAction(nameof(Getir), new { id = olusan!.Id }, olusan.ToDto());
    }

    // POST api/randevular/7/onayla  ve  /reddet : admin veya ilgili veteriner
    [HttpPost("{id:int}/onayla")]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public Task<ActionResult<RandevuDto>> Onayla(int id) => Durum(id, RandevuDurumu.Onaylandi);

    [HttpPost("{id:int}/reddet")]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public Task<ActionResult<RandevuDto>> Reddet(int id) => Durum(id, RandevuDurumu.Reddedildi);

    private async Task<ActionResult<RandevuDto>> Durum(int id, RandevuDurumu durum)
    {
        var sonuc = await _randevular.DurumDegistirAsync(id, durum, Kullanici);
        if (sonuc.Yok) return NotFound(new { hata = sonuc.Hata });
        if (!sonuc.Basarili) return BadRequest(new { hata = sonuc.Hata });
        return Ok(sonuc.Randevu!.ToDto());
    }

    // DELETE api/randevular/7 : 204 / 400 / 404
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _randevular.SilAsync(id, Kullanici);
        if (sonuc.Yok) return NotFound(new { hata = sonuc.Hata });
        if (!sonuc.Basarili) return BadRequest(new { hata = sonuc.Hata });
        return NoContent();
    }
}
