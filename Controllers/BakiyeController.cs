using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Models;

namespace Proje406.Controllers
{
    public class BakiyeController : Controller
    {
        private readonly Proje406DBContext _context;
        private readonly IWebHostEnvironment _env;

        public BakiyeController(Proje406DBContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /Bakiye/
        public async Task<IActionResult> Index()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null)
                return RedirectToAction("Login", "Auth");

            var kullanici = await _context.Kullanicilar
                .Include(k => k.BakiyeTalepleri)
                .Include(k => k.AliciTalepleri)
                    .ThenInclude(k => k.Urun)
                .Include(k => k.AliciTalepleri)
                    .ThenInclude(k => k.KiralamaEkHizmetler)
                        .ThenInclude(eh => eh.EkHizmet)
                .FirstOrDefaultAsync(k => k.Id == kullaniciId.Value);

            if (kullanici == null)
                return NotFound();

            var talepler = kullanici.BakiyeTalepleri
                .OrderByDescending(t => t.TalepTarihi)
                .ToList();

            var kiralamaHarcamalari = kullanici.AliciTalepleri
                .Where(k => k.Durum == "KiralamaSonlandi")
                .Select(k => new BakiyeIslem
                {
                    Tutar = -1 * 
                        ((k.BitisTarihi - k.BaslangicTarihi).Days * k.Urun.Fiyat)
                        
                    ,
                    Tarih = k.BitisTarihi,
                    Tip = "Satın Alma",
                    Aciklama = $"{k.Urun.Isim} kiralama harcaması ({(k.BitisTarihi - k.BaslangicTarihi).Days} gün)",
                    Durum = "Tamamlandı"
                });

            var model = new BakiyeViewModel
            {
                Bakiye = kullanici.Bakiye,
                SonGuncelleme = talepler.FirstOrDefault()?.TalepTarihi ?? DateTime.Now,
                Gecmis = talepler.Select(t => new BakiyeIslem
                {
                    Tutar = t.Tutar,
                    Tarih = t.TalepTarihi,
                    Tip = t.Tip,
                    Aciklama = t.Aciklama,
                    Durum = t.OnaylandiMi ? "Onaylandı" : "İnceleniyor"
                }).Concat(kiralamaHarcamalari).OrderByDescending(x => x.Tarih).ToList()
            };

            return View(model);
        }

        // POST: /Bakiye/Yukle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Yukle(decimal Tutar, IFormFile? DekontDosyasi)
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null || Tutar < 10 || DekontDosyasi == null)
                return RedirectToAction("Index");

            var uploads = Path.Combine(_env.WebRootPath, "uploads", "dekontlar");
            Directory.CreateDirectory(uploads);

            var fileName = $"{Guid.NewGuid()}_{DekontDosyasi.FileName}";
            var path = Path.Combine(uploads, fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await DekontDosyasi.CopyToAsync(stream);
            }

            var talep = new BakiyeTalebi
            {
                KullaniciId = kullaniciId.Value,
                Tutar = Tutar,
                DekontResmiUrl = "/uploads/dekontlar/" + fileName,
                TalepTarihi = DateTime.Now,
                Tip = "Yükleme",
                Aciklama = "Banka üzerinden bakiye yükleme",
                OnaylandiMi = false
            };

            _context.BakiyeTalepleri.Add(talep);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = "Yükleme talebiniz başarıyla iletildi.";
            return RedirectToAction("Index");
        }
    }
}
