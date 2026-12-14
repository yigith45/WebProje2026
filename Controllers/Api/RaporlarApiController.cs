using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)] // yalnızca admin; diğer roller 403 alır
public class RaporlarApiController : ApiTemelController
{
    private readonly IRaporService _rapor;
    public RaporlarApiController(IRaporService rapor) => _rapor = rapor;

    // GET api/raporlar/hizmet-ozeti?baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet("hizmet-ozeti")]
    public async Task<ActionResult<List<HizmetOzetDto>>> HizmetOzeti([FromQuery] DateTime? baslangic, [FromQuery] DateTime? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis < baslangic)
            return BadRequest(new { hata = "bitis, baslangic tarihinden önce olamaz." });
        return Ok(await _rapor.HizmetOzetiAsync(baslangic, bitis));
    }
}
