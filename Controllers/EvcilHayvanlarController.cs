using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class EvcilHayvanlarController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long EnFazlaBoyut = 2 * 1024 * 1024; // 2 MB

    private readonly IEvcilHayvanService _servis;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanlarController(IEvcilHayvanService servis, IWebHostEnvironment env)
    {
        _servis = servis;
        _env = env;
    }

    public async Task<IActionResult> Index() => View(await _servis.ListeAsync(User.ToKullanici()));

    // Başkasının hayvanının id'si yazılırsa servis null döner ve 404 veririz (varlığını da belli etmeyiz).
    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await _servis.GetirAsync(id, User.ToKullanici());
        return hayvan == null ? NotFound() : View(hayvan);
    }

    [Authorize(Roles = Roller.Uye)]
    public IActionResult Create() => View(new EvcilHayvanFormViewModel());

    [Authorize(Roles = Roller.Uye)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
    {
        Dogrula(model);
        if (!ModelState.IsValid) return View(model);

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad, Tur = model.Tur, Irk = model.Irk,
            DogumTarihi = model.DogumTarihi, Kilo = model.Kilo,
            FotografYolu = await FotografKaydet(model.Fotograf)
        };
        await _servis.EkleAsync(hayvan, User.ToKullanici());
        TempData["Mesaj"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var k = User.ToKullanici();
        var hayvan = await _servis.GetirAsync(id, k);
        if (hayvan == null || !(k.Admin || hayvan.SahipId == k.Id)) return NotFound();

        return View(new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id, Ad = hayvan.Ad, Tur = hayvan.Tur, Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi, Kilo = hayvan.Kilo, MevcutFotograf = hayvan.FotografYolu
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        Dogrula(model);
        if (!ModelState.IsValid) return View(model);

        var yeniFoto = await FotografKaydet(model.Fotograf);
        var form = new EvcilHayvan
        {
            Id = id, Ad = model.Ad, Tur = model.Tur, Irk = model.Irk,
            DogumTarihi = model.DogumTarihi, Kilo = model.Kilo, FotografYolu = yeniFoto
        };
        if (!await _servis.GuncelleAsync(form, User.ToKullanici()))
        {
            FotografSil(yeniFoto); // yetkisiz istekte yüklenen dosyayı temizle
            return NotFound();
        }
        TempData["Mesaj"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var k = User.ToKullanici();
        var hayvan = await _servis.GetirAsync(id, k);
        if (hayvan == null || !(k.Admin || hayvan.SahipId == k.Id)) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var k = User.ToKullanici();
        var hayvan = await _servis.GetirAsync(id, k);
        var foto = hayvan?.FotografYolu;
        if (!await _servis.SilAsync(id, k)) return NotFound();
        FotografSil(foto);
        TempData["Mesaj"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void Dogrula(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");

        if (model.Fotograf is { Length: > 0 } f)
        {
            var uzanti = Path.GetExtension(f.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError(nameof(model.Fotograf), "Yalnızca jpg, png veya webp yüklenebilir.");
            else if (f.Length > EnFazlaBoyut)
                ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");
        }
    }

    // Dosya adı kullanıcıdan alınmaz; rastgele bir ad üretilir.
    private async Task<string?> FotografKaydet(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0) return null;
        var ad = Guid.NewGuid().ToString("N") + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var klasor = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        await using var akis = System.IO.File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(akis);
        return "/uploads/" + ad;
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;
        var tam = Path.Combine(_env.WebRootPath, "uploads", Path.GetFileName(yol));
        if (System.IO.File.Exists(tam)) System.IO.File.Delete(tam);
    }
}
