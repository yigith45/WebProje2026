using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Hekimin haftalık müsaitlik saatleri. Randevu yalnızca bu aralıklara alınabilir.
[Authorize(Roles = Roller.Admin)]
public class MusaitlikController : Controller
{
    private readonly ApplicationDbContext _db;
    public MusaitlikController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(int veterinerId)
    {
        var vet = await _db.Veterinerler.Include(v => v.MusaitlikSaatleri).FirstOrDefaultAsync(v => v.Id == veterinerId);
        return vet == null ? NotFound() : View(vet);
    }

    public async Task<IActionResult> Create(int veterinerId)
    {
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == veterinerId)) return NotFound();
        ViewBag.Gunler = Yardimci.GunListesi(DayOfWeek.Monday);
        return View(new MusaitlikSaati { VeterinerId = veterinerId, Baslangic = TimeSpan.FromHours(9), Bitis = TimeSpan.FromHours(17) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinerId,Gun,Baslangic,Bitis")] MusaitlikSaati model)
    {
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == model.VeterinerId)) return NotFound();
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            ViewBag.Gunler = Yardimci.GunListesi(model.Gun);
            return View(model);
        }
        _db.MusaitlikSaatleri.Add(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik saati eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = model.VeterinerId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var m = await _db.MusaitlikSaatleri.FindAsync(id);
        if (m == null) return NotFound();
        ViewBag.Gunler = Yardimci.GunListesi(m.Gun);
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Gun,Baslangic,Bitis")] MusaitlikSaati form)
    {
        if (id != form.Id) return BadRequest();
        var m = await _db.MusaitlikSaatleri.FindAsync(id);
        if (m == null) return NotFound();

        form.VeterinerId = m.VeterinerId;
        await Dogrula(form);
        if (!ModelState.IsValid)
        {
            ViewBag.Gunler = Yardimci.GunListesi(form.Gun);
            return View(form);
        }
        m.Gun = form.Gun;
        m.Baslangic = form.Baslangic;
        m.Bitis = form.Bitis;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik saati güncellendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = m.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var m = await _db.MusaitlikSaatleri.FindAsync(id);
        if (m == null) return NotFound();
        _db.MusaitlikSaatleri.Remove(m);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik saati silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId = m.VeterinerId });
    }

    // Başlangıç < bitiş ve aynı günde başka aralıkla çakışmama kuralları
    private async Task Dogrula(MusaitlikSaati m)
    {
        if (m.Baslangic >= m.Bitis)
        {
            ModelState.AddModelError("", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }
        var cakisiyor = await _db.MusaitlikSaatleri.AnyAsync(x =>
            x.VeterinerId == m.VeterinerId && x.Gun == m.Gun && x.Id != m.Id &&
            x.Baslangic < m.Bitis && m.Baslangic < x.Bitis);
        if (cakisiyor)
            ModelState.AddModelError("", "Bu gün için girilen aralık mevcut bir aralıkla çakışıyor.");
    }
}
