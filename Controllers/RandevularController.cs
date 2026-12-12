using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private readonly IRandevuService _servis;
    private readonly IEvcilHayvanService _hayvanlar;

    public RandevularController(IRandevuService servis, IEvcilHayvanService hayvanlar)
    {
        _servis = servis;
        _hayvanlar = hayvanlar;
    }

    public async Task<IActionResult> Index() => View(await _servis.ListeAsync(User.ToKullanici()));

    public async Task<IActionResult> Details(int id)
    {
        var randevu = await _servis.GetirAsync(id, User.ToKullanici());
        return randevu == null ? NotFound() : View(randevu);
    }

    // ---------- Randevu al ----------
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        var model = new RandevuFormViewModel { EvcilHayvanId = evcilHayvanId ?? 0 };
        await ListeleriDoldur(model);
        return View(model);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RandevuFormViewModel model)
    {
        SaatSecildiMi(model);
        if (!ModelState.IsValid) { await ListeleriDoldur(model); return View(model); }

        var sonuc = await _servis.OlusturAsync(
            new RandevuIstegi(model.EvcilHayvanId, model.HizmetId, model.VeterinerId!.Value, model.Baslangic!.Value),
            User.ToKullanici());

        if (sonuc.Yok) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!); // çakışma varsa nedeni gösterilir
            await ListeleriDoldur(model);
            return View(model);
        }
        TempData["Mesaj"] = "Randevunuz oluşturuldu. Onay bekliyor.";
        return RedirectToAction(nameof(Index));
    }

    // Sayfadaki jQuery bu uca istek atıp seçilen gün için boş saatleri listeler.
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
    {
        var liste = await _servis.UygunSaatlerAsync(hizmetId, tarih);
        return Json(liste.Select(s => new
        {
            veterinerId = s.VeterinerId,
            veteriner = s.VeterinerAdSoyad,
            baslangic = s.Baslangic.ToString("yyyy-MM-ddTHH:mm"),
            saat = s.Baslangic.ToString("HH:mm") + " - " + s.Bitis.ToString("HH:mm")
        }));
    }

    // ---------- Düzenle (yalnızca "Bekliyor" durumunda) ----------
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await _servis.GetirAsync(id, User.ToKullanici());
        if (randevu == null) return NotFound();
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular değiştirilebilir.";
            return RedirectToAction(nameof(Index));
        }

        var model = new RandevuFormViewModel
        {
            Id = randevu.Id, EvcilHayvanId = randevu.EvcilHayvanId, HayvanAdi = randevu.EvcilHayvan?.Ad,
            HizmetId = randevu.HizmetId, VeterinerId = randevu.VeterinerId,
            Baslangic = randevu.Baslangic, Tarih = randevu.Baslangic.Date, Duzenleme = true
        };
        await ListeleriDoldur(model);
        return View(model);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RandevuFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        model.Duzenleme = true;
        SaatSecildiMi(model);
        if (!ModelState.IsValid) { await ListeleriDoldur(model); return View(model); }

        var sonuc = await _servis.GuncelleAsync(id,
            new RandevuIstegi(model.EvcilHayvanId, model.HizmetId, model.VeterinerId!.Value, model.Baslangic!.Value),
            User.ToKullanici());

        if (sonuc.Yok) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!);
            await ListeleriDoldur(model);
            return View(model);
        }
        TempData["Mesaj"] = "Randevu güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Onay / Ret (Admin veya ilgili veteriner) ----------
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla(int id) => DurumIslemi(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet(int id) => DurumIslemi(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.");

    private async Task<IActionResult> DurumIslemi(int id, RandevuDurumu durum, string basariMesaji)
    {
        var sonuc = await _servis.DurumDegistirAsync(id, durum, User.ToKullanici());
        if (sonuc.Yok) return NotFound();
        if (sonuc.Basarili) TempData["Mesaj"] = basariMesaji; else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Muayene notu ----------
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await _servis.GetirAsync(id, User.ToKullanici());
        if (randevu == null) return NotFound();
        return View(new MuayeneNotuViewModel
        {
            Id = id, Not = randevu.MuayeneNotu,
            Ozet = $"{randevu.EvcilHayvan?.Ad} - {randevu.Hizmet?.Ad} - {randevu.Baslangic:dd.MM.yyyy HH:mm}"
        });
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(int id, MuayeneNotuViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _servis.MuayeneNotuAsync(id, model.Not, User.ToKullanici());
        if (sonuc.Yok) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!);
            return View(model);
        }
        TempData["Mesaj"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- İptal / Sil ----------
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await _servis.GetirAsync(id, User.ToKullanici());
        return randevu == null ? NotFound() : View(randevu);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var sonuc = await _servis.SilAsync(id, User.ToKullanici());
        if (sonuc.Yok) return NotFound();
        if (sonuc.Basarili) TempData["Mesaj"] = "Randevu silindi."; else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------
    private void SaatSecildiMi(RandevuFormViewModel model)
    {
        if (model.VeterinerId is null or <= 0 || model.Baslangic is null)
            ModelState.AddModelError("", "Lütfen listeden bir randevu saati seçiniz.");
    }

    private async Task ListeleriDoldur(RandevuFormViewModel model)
    {
        model.Hizmetler = await _servis.HizmetListesiAsync();
        if (!model.Duzenleme)
            model.Hayvanlar = await _hayvanlar.ListeAsync(User.ToKullanici());
    }
}
