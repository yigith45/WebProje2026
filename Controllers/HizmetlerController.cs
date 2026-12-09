using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly ApplicationDbContext _db;
    public HizmetlerController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await _db.Hizmetler.Include(h => h.Veterinerler).FirstOrDefaultAsync(h => h.Id == id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    public IActionResult Create() => View(new Hizmet());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (!ModelState.IsValid) return View(hizmet);
        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret")] Hizmet form)
    {
        if (id != form.Id) return BadRequest();
        if (!ModelState.IsValid) return View(form);

        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        hizmet.Ad = form.Ad;
        hizmet.Aciklama = form.Aciklama;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        // Randevusu olan hizmet silinemez (geçmiş kayıtlar bozulmasın)
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }
        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
