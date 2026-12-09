using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

// Tek klinik üzerinde çalışıyoruz: ilk Klinik kaydı sistemin kliniğidir.
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _db;
    public KlinikController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var klinik = await _db.Klinikler.Include(k => k.CalismaSaatleri).OrderBy(k => k.Id).FirstOrDefaultAsync();
        return klinik == null ? NotFound() : View(klinik);
    }

    public async Task<IActionResult> Edit()
    {
        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
        return klinik == null ? NotFound() : View(klinik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Id,Ad,Adres,Telefon")] Klinik form)
    {
        if (!ModelState.IsValid) return View(form);
        var klinik = await _db.Klinikler.FindAsync(form.Id);
        if (klinik == null) return NotFound();

        klinik.Ad = form.Ad;
        klinik.Adres = form.Adres;
        klinik.Telefon = form.Telefon;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> SaatCreate()
    {
        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
        if (klinik == null) return NotFound();
        ViewBag.Gunler = Yardimci.GunListesi(DayOfWeek.Monday);
        return View(new KlinikCalismaSaati { KlinikId = klinik.Id, Acilis = TimeSpan.FromHours(9), Kapanis = TimeSpan.FromHours(18) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaatCreate([Bind("KlinikId,Gun,Acilis,Kapanis")] KlinikCalismaSaati model)
    {
        if (model.Acilis >= model.Kapanis)
            ModelState.AddModelError("", "Kapanış saati açılış saatinden sonra olmalıdır.");
        else if (await _db.KlinikCalismaSaatleri.AnyAsync(s => s.KlinikId == model.KlinikId && s.Gun == model.Gun))
            ModelState.AddModelError("", "Bu gün için zaten bir çalışma saati tanımlı. Önce onu silin.");

        if (!ModelState.IsValid)
        {
            ViewBag.Gunler = Yardimci.GunListesi(model.Gun);
            return View(model);
        }
        _db.KlinikCalismaSaatleri.Add(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Çalışma saati eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaatDelete(int id)
    {
        var s = await _db.KlinikCalismaSaatleri.FindAsync(id);
        if (s == null) return NotFound();
        _db.KlinikCalismaSaatleri.Remove(s);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Index));
    }
}
