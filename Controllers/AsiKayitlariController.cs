using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly IEvcilHayvanService _servis;
    public AsiKayitlariController(IEvcilHayvanService servis) => _servis = servis;

    public async Task<IActionResult> Create(int evcilHayvanId)
    {
        var hayvan = await _servis.GetirAsync(evcilHayvanId, User.ToKullanici());
        if (hayvan == null) return NotFound();
        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi { EvcilHayvanId = evcilHayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi model)
    {
        Dogrula(model);
        if (!ModelState.IsValid) return await FormuGoster(model);

        if (!await _servis.AsiEkleAsync(model, User.ToKullanici())) return NotFound();
        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = model.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var asi = await _servis.AsiGetirAsync(id, User.ToKullanici());
        if (asi == null) return NotFound();
        ViewBag.HayvanAdi = asi.EvcilHayvan?.Ad;
        return View(asi);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi form)
    {
        if (id != form.Id) return BadRequest();
        Dogrula(form);
        if (!ModelState.IsValid) return await FormuGoster(form);

        var mevcut = await _servis.AsiGetirAsync(id, User.ToKullanici());
        if (mevcut == null || !await _servis.AsiGuncelleAsync(form, User.ToKullanici())) return NotFound();
        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = mevcut.EvcilHayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var asi = await _servis.AsiGetirAsync(id, User.ToKullanici());
        return asi == null ? NotFound() : View(asi);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asi = await _servis.AsiGetirAsync(id, User.ToKullanici());
        if (asi == null || !await _servis.AsiSilAsync(id, User.ToKullanici())) return NotFound();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    private void Dogrula(AsiKaydi asi)
    {
        if (asi.YapilmaTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(asi.YapilmaTarihi), "Yapıldığı tarih gelecekte olamaz.");
        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi.Value.Date <= asi.YapilmaTarihi.Date)
            ModelState.AddModelError(nameof(asi.SonrakiDozTarihi), "Sonraki doz tarihi yapıldığı tarihten sonra olmalıdır.");
    }

    private async Task<IActionResult> FormuGoster(AsiKaydi model)
    {
        var hayvan = await _servis.GetirAsync(model.EvcilHayvanId, User.ToKullanici());
        ViewBag.HayvanAdi = hayvan?.Ad;
        return View(model.Id == 0 ? "Create" : "Edit", model);
    }
}
