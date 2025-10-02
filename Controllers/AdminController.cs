using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Models;

namespace Proje406.Controllers
{
    public class AdminController : Controller
    {
        private readonly Proje406DBContext _context;

        public AdminController(Proje406DBContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> AdminIndex()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null)
                return RedirectToAction("Login", "Auth");
            var kullanici = await _context.Kullanicilar.FindAsync(kullaniciId);
            if (kullanici == null || kullanici.Rol != "Admin")
                return RedirectToAction("Login", "Auth");


            var bekleyenDekontlar = await _context.BakiyeTalepleri
                .Include(t => t.Kullanici)
                .Where(t => !t.OnaylandiMi)
                .ToListAsync();

            var bekleyenKimlikler = await _context.Kullanicilar
                .Where(k => k.EhliyetBelgesiUrl != null && !k.EhliyetDogrulandiMi)
                .ToListAsync();

            var erkenBitirmeTalepleri = await _context.KiralamaTalepleri
                .Include(t => t.Urun)
                .Include(t => t.Alici)
                
                .ToListAsync();

            ViewBag.ErkenBitirmeTalepleri = erkenBitirmeTalepleri;

            var toplamKullanici = await _context.Kullanicilar.CountAsync();
            var toplamBakiye = await _context.Kullanicilar.SumAsync(k => k.Bakiye);
            var toplamUrun = await _context.Urunler.CountAsync();

            ViewBag.ToplamKullanici = toplamKullanici;
            ViewBag.ToplamBakiye = toplamBakiye;
            ViewBag.ToplamUrun = toplamUrun;

            ViewBag.BekleyenDekontSayisi = bekleyenDekontlar.Count;
            ViewBag.BekleyenKimlikSayisi = bekleyenKimlikler.Count;

            ViewBag.Dekontlar = bekleyenDekontlar;
            ViewBag.Kimlikler = bekleyenKimlikler;

            var teslimGorselleri = await _context.KiralamaTalepleri
            .Include(k => k.Alici)
            .Where(k => k.TeslimGorselYolu != null && k.Durum == "KiralamaSonlandi")
            .ToListAsync();

            ViewBag.TeslimGorselleri = teslimGorselleri;

            return View("AdminIndex");
        }

        [HttpPost]
        public async Task<IActionResult> DekontOnayla(int id)
        {
            var talep = await _context.BakiyeTalepleri.Include(t => t.Kullanici).FirstOrDefaultAsync(t => t.Id == id);
            if (talep != null && !talep.OnaylandiMi)
            {
                talep.OnaylandiMi = true;
                talep.OnayTarihi = DateTime.Now;
                talep.Kullanici.Bakiye += talep.Tutar;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("AdminIndex");
        }

        [HttpPost]
        public async Task<IActionResult> KimlikOnayla(int id)
        {
            var kullanici = await _context.Kullanicilar.FindAsync(id);
            if (kullanici != null && !kullanici.EhliyetDogrulandiMi)
            {
                kullanici.EhliyetDogrulandiMi = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("AdminIndex");
        }

        [HttpPost]
        public async Task<IActionResult> DekontReddet(int id)
        {
            var talep = await _context.BakiyeTalepleri.FindAsync(id);
            if (talep != null)
            {
                _context.BakiyeTalepleri.Remove(talep);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("AdminIndex");
        }

        [HttpPost]
        public async Task<IActionResult> KimlikReddet(int id)
        {
            var kullanici = await _context.Kullanicilar.FindAsync(id);
            if (kullanici != null)
            {
                kullanici.EhliyetBelgesiUrl = null;
                kullanici.EhliyetYuklemeTarihi = null;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("AdminIndex");
        }
       
    }
}
