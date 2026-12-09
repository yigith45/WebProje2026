using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    public AdminController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
        ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenRandevu = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        return View();
    }
}
