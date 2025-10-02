using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Models;

namespace Proje_312.Controllers
{
    public class UrunController : Controller
    {
        private readonly Proje406DBContext _context;

        public UrunController(Proje406DBContext context)
        {
            _context = context;
        }

        // Tüm ürünleri filtrele
        public async Task<IActionResult> TumUrunler(
            string? kategori,
            [FromQuery] List<string>? durum,
            string? konum,
            decimal? minFiyat,
            decimal? maxFiyat,
            string? tarih)
        {
            var query = _context.Urunler
                .Include(u => u.Konum)
                .Include(u => u.KiralamaTalepleri) // 🔥 BURASI ŞART!
                .AsQueryable();

            if (!string.IsNullOrEmpty(kategori))
                query = query.Where(u => u.Kategori == kategori);

            if (durum != null && durum.Any())
                query = query.Where(u => durum.Contains(u.Durum));

            if (!string.IsNullOrEmpty(konum))
                query = query.Where(u => u.Konum.Ad == konum);

            if (minFiyat.HasValue)
                query = query.Where(u => u.Fiyat >= minFiyat);

            if (maxFiyat.HasValue)
                query = query.Where(u => u.Fiyat <= maxFiyat);

            if (!string.IsNullOrEmpty(tarih))
            {
                var now = DateTime.Now;
                DateTime minDate = tarih switch
                {
                    "Bugün" => now.Date,
                    "Son7Gün" => now.AddDays(-7),
                    "Son30Gün" => now.AddDays(-30),
                    _ => DateTime.MinValue
                };
                query = query.Where(u => u.EklenmeTarihi >= minDate);
            }

            var urunler = await query
                .OrderByDescending(u => u.EklenmeTarihi)
                .ToListAsync();

            foreach (var urun in urunler)
            {
                await GuncelDurumuAyarlaAsync(urun);
            }

            var viewModel = new UrunListeViewModel
            {
                Urunler = urunler,
                Kategoriler = await _context.Urunler.Select(u => u.Kategori).Distinct().ToListAsync(),
                Durumlar = await _context.Urunler.Select(u => u.Durum).Distinct().ToListAsync(),
                Konumlar = await _context.Konumlar.Select(k => k.Ad).ToListAsync(),
                SeciliKategori = kategori,
                SeciliDurumlar = durum ?? new List<string>(),
                SeciliKonum = konum,
                MinFiyat = minFiyat,
                MaxFiyat = maxFiyat,
                SeciliTarih = tarih
            };

            return View(viewModel);
        }

        // Ürün detay sayfası (her zaman erişilebilir)
        public async Task<IActionResult> UrunDetay(int id)
        {
            var urun = await _context.Urunler
                .Include(u => u.Kullanici)
                .Include(u => u.Konum)
                .Include(u => u.KiralamaTalepleri)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (urun == null)
                return NotFound();

            // 🔧 Kirada mı kontrolü (erken bitirme durumu da dahil)
            bool kiradaMi = urun.KiralamaTalepleri != null && urun.KiralamaTalepleri.Any(k =>
     k.Durum != "KiralamaSonlandi");

            ViewBag.KiradaMi = kiradaMi;

            var benzerUrunler = await _context.Urunler
                .Where(u => u.Kategori == urun.Kategori && u.Id != urun.Id && u.Bulunabilir)
                .OrderByDescending(u => u.EklenmeTarihi)
                .Take(4)
                .ToListAsync();

            ViewBag.BenzerUrunler = benzerUrunler;
            ViewBag.EkHizmetler = await _context.EkHizmetler.ToListAsync();

            return View(urun);
        }

        // Ürün durumu async olarak güncellenir
        private async Task GuncelDurumuAyarlaAsync(Urun urun)
        {
            var kiralamaVarMi = await _context.KiralamaTalepleri.AnyAsync(kt =>
                kt.UrunId == urun.Id &&
                kt.Durum != "Reddedildi" &&
                kt.Durum != "KiralamaSonlandi" && // ❗ Bu artık sona erdiğini belirtiyor
                kt.BaslangicTarihi <= DateTime.Now &&
                kt.BitisTarihi >= DateTime.Now
            );

            urun.Durum = kiralamaVarMi ? "Kirada" : "Müsait";
            urun.Bulunabilir = !kiralamaVarMi;

            _context.Urunler.Update(urun);
            await _context.SaveChangesAsync(); // veritabanına işle
        }
    }
}
