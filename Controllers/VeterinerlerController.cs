using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IActionResult> Index() =>
        View(await _db.Veterinerler.Include(v => v.Uzmanliklar).Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var vet = await _db.Veterinerler
            .Include(v => v.Uzmanliklar).Include(v => v.Hizmetler).Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == id);
        return vet == null ? NotFound() : View(vet);
    }

    public async Task<IActionResult> Create() => View(await FormuDoldur(new VeterinerFormViewModel()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        // Yeni hekimde giriş bilgileri zorunlu
        if (string.IsNullOrWhiteSpace(model.Email))
            ModelState.AddModelError(nameof(model.Email), "E-posta zorunludur.");
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Şifre zorunludur.");
        if (!ModelState.IsValid) return View(await FormuDoldur(model));

        var user = new ApplicationUser
        {
            UserName = model.Email, Email = model.Email,
            AdSoyad = model.AdSoyad, EmailConfirmed = true
        };
        var sonuc = await _users.CreateAsync(user, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError("", e.Description);
            return View(await FormuDoldur(model));
        }
        await _users.AddToRoleAsync(user, Roller.Veteriner);

        var vet = new Veteriner { AdSoyad = model.AdSoyad, KullaniciId = user.Id };
        await SecimleriUygula(vet, model);
        _db.Veterinerler.Add(vet);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _db.Veterinerler
            .Include(v => v.Uzmanliklar).Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = vet.Id, AdSoyad = vet.AdSoyad,
            UzmanlikIds = vet.Uzmanliklar.Select(u => u.Id).ToList(),
            HizmetIds = vet.Hizmetler.Select(h => h.Id).ToList()
        };
        return View(await FormuDoldur(model));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        // Düzenlemede e-posta/şifre alanları kullanılmaz
        ModelState.Remove(nameof(model.Email));
        ModelState.Remove(nameof(model.Sifre));
        if (!ModelState.IsValid) return View(await FormuDoldur(model));

        var vet = await _db.Veterinerler
            .Include(v => v.Uzmanliklar).Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        vet.AdSoyad = model.AdSoyad;
        await SecimleriUygula(vet, model);
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _db.Veterinerler.FindAsync(id);
        return vet == null ? NotFound() : View(vet);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _db.Veterinerler.FindAsync(id);
        if (vet == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu veterinerin randevuları bulunduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = vet.KullaniciId;
        _db.Veterinerler.Remove(vet);
        await _db.SaveChangesAsync();

        // Giriş hesabı da silinir
        if (kullaniciId != null)
        {
            var user = await _users.FindByIdAsync(kullaniciId);
            if (user != null) await _users.DeleteAsync(user);
        }
        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki onay kutularına göre uzmanlık ve hizmet ilişkilerini yeniden kurar
    private async Task SecimleriUygula(Veteriner vet, VeterinerFormViewModel model)
    {
        vet.Uzmanliklar.Clear();
        vet.Uzmanliklar.AddRange(await _db.Uzmanliklar.Where(u => model.UzmanlikIds.Contains(u.Id)).ToListAsync());
        vet.Hizmetler.Clear();
        vet.Hizmetler.AddRange(await _db.Hizmetler.Where(h => model.HizmetIds.Contains(h.Id)).ToListAsync());
    }

    private async Task<VeterinerFormViewModel> FormuDoldur(VeterinerFormViewModel model)
    {
        model.TumUzmanliklar = await _db.Uzmanliklar.OrderBy(u => u.Ad).ToListAsync();
        model.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return model;
    }
}
