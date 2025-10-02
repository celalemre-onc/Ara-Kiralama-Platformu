using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Models;

namespace Proje406.Controllers
{
    public class SatinalController : Controller
    {
        private readonly Proje406DBContext _context;

        public SatinalController(Proje406DBContext context)
        {
            _context = context;
        }

        // 1. Kiralama başlatılır
        [HttpPost]
        public async Task<IActionResult> SatinAl(int urunId, List<int> secilenEkHizmetler)
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null) return RedirectToAction("Login", "Auth");

            var urun = await _context.Urunler.Include(u => u.Kullanici).FirstOrDefaultAsync(u => u.Id == urunId);
            if (urun == null || !urun.Bulunabilir)
            {
                TempData["Hata"] = "Ürün bulunamadı veya kiralanamaz.";
                return RedirectToAction("UrunDetay", "Urun", new { id = urunId });
            }

            var alici = await _context.Kullanicilar.FindAsync(kullaniciId);
            if (alici == null || alici.Id == urun.KullaniciId)
            {
                TempData["Hata"] = "Kendi ilanınızı kiralayamazsınız.";
                return RedirectToAction("UrunDetay", "Urun", new { id = urunId });
            }

            // Ek hizmetler
            var ekHizmetler = await _context.EkHizmetler
                .Where(e => secilenEkHizmetler.Contains(e.Id))
                .ToListAsync();

            decimal ekHizmetTutari = ekHizmetler.Sum(e => e.Fiyat);
            decimal pesinTutar = urun.Fiyat + ekHizmetTutari;

            if (alici.Bakiye < pesinTutar)
            {
                TempData["Hata"] = $"Toplam ücret ({pesinTutar:N2} TL) bakiyenizi aşıyor.";
                return RedirectToAction("UrunDetay", "Urun", new { id = urunId });
            }

            // Bakiye düş
            alici.Bakiye -= pesinTutar;
            _context.Kullanicilar.Update(alici);

            // Kiralama oluştur
            var talep = new KiralamaTalebi
            {
                UrunId = urun.Id,
                SaticiId = urun.KullaniciId,
                AliciId = alici.Id,
                BaslangicTarihi = DateTime.Now,
                Durum = "Bekliyor",
                ToplamTutar = pesinTutar
            };
            _context.KiralamaTalepleri.Add(talep);
            await _context.SaveChangesAsync();

            // Ek hizmetleri ilişkilendir
            foreach (var hizmet in ekHizmetler)
            {
                _context.Add(new KiralamaEkHizmet
                {
                    KiralamaTalebiId = talep.Id,
                    EkHizmetId = hizmet.Id
                });
            }

            // İşlem geçmişi
            _context.BakiyeTalepleri.Add(new BakiyeTalebi
            {
                KullaniciId = alici.Id,
                Tutar = -pesinTutar,
                Tip = "Satın Alma",
                Aciklama = $"'{urun.Isim}' kiralandı. (1 gün peşin + {ekHizmetTutari:N2} TL ek hizmet)",
                TalepTarihi = DateTime.Now,
                OnaylandiMi = true
            });

            // Mesaj gönder
            _context.Mesajlar.Add(new Mesaj
            {
                GonderenId = alici.Id,
                AliciId = urun.KullaniciId,
                Icerik = $"{alici.Isim}, '{urun.Isim}' ürünü için kiralama talebi gönderdi.",
                GonderilmeTarihi = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return RedirectToAction("Detay", new { id = talep.Id });
        }

        [HttpPost]
        public async Task<IActionResult> TeslimAl(int id)
        {
            var talep = await _context.KiralamaTalepleri
                .FirstOrDefaultAsync(t => t.Id == id);

            if (talep == null) return NotFound();

            // Yalnızca "Teslim Edildi" olarak işaretle
            talep.Durum = "TeslimEdildi";

            await _context.SaveChangesAsync();
            return RedirectToAction("Detay", new { id });
        }
        [HttpPost]
        public async Task<IActionResult> KiralamaSonlandir(int id, IFormFile teslimGorsel)
        {
            var talep = await _context.KiralamaTalepleri
                .Include(t => t.Urun)
                .Include(t => t.Satici)
                .Include(t => t.Alici)
                .Include(t => t.KiralamaEkHizmetler)
                    .ThenInclude(kh => kh.EkHizmet)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (talep == null || talep.Durum != "Tamamlandi")
                return RedirectToAction("Detay", new { id });

            if (teslimGorsel == null || teslimGorsel.Length == 0)
            {
                TempData["Hata"] = "Lütfen teslim görseli yükleyin.";
                return RedirectToAction("Adimlar", new { id });
            }

            // 📸 Görsel yükle
            var dosyaAdi = Guid.NewGuid() + Path.GetExtension(teslimGorsel.FileName);
            var yol = Path.Combine("wwwroot/images/teslimler", dosyaAdi);
            Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
            using (var stream = new FileStream(yol, FileMode.Create))
            {
                await teslimGorsel.CopyToAsync(stream);
            }
            talep.TeslimGorselYolu = "/images/teslimler/" + dosyaAdi;

            // 🔢 Gerçek süre
            var baslangic = talep.BaslangicTarihi;
            var bitis = DateTime.Now;
            int gun = (bitis - baslangic).Days;
            if (gun <= 0) gun = 1;

            // 💸 Ücretler
            var toplamUrunTutari = talep.Urun.Fiyat * gun;
            var pesinUrunTutari = talep.Urun.Fiyat; // 1 günlük ürün bedeli zaten ödenmişti
            var ekHizmetTutari = talep.KiralamaEkHizmetler.Sum(k => k.EkHizmet.Fiyat);
            var fark = toplamUrunTutari - pesinUrunTutari; // sadece ürün için fark

            // 🧾 Alıcıdan sadece farkı al
            if (fark > 0)
            {
                talep.Alici.Bakiye -= fark;
                _context.Kullanicilar.Update(talep.Alici);

                _context.BakiyeTalepleri.Add(new BakiyeTalebi
                {
                    KullaniciId = talep.AliciId,
                    Tutar = -fark,
                    Tip = "Satın Alma",
                    Aciklama = $"'{talep.Urun.Isim}' kiralama ek ücret (fazladan {gun - 1} gün)",
                    TalepTarihi = DateTime.Now,
                    OnaylandiMi = true
                });
            }

            // 💰 Satıcıya: tüm ürün bedeli (tüm günler) + ek hizmet
            var toplamSaticiGeliri = toplamUrunTutari + ekHizmetTutari;
            talep.Satici.Bakiye += toplamSaticiGeliri;
            _context.Kullanicilar.Update(talep.Satici);

            _context.BakiyeTalepleri.Add(new BakiyeTalebi
            {
                KullaniciId = talep.SaticiId,
                Tutar = toplamSaticiGeliri,
                Tip = "Satış Geliri",
                Aciklama = $"'{talep.Urun.Isim}' kiralama tamamlandı. ({gun} gün + ek hizmetler)",
                TalepTarihi = DateTime.Now,
                OnaylandiMi = true
            });

            // 🔄 Güncellemeler
            talep.Durum = "KiralamaSonlandi";
            talep.BitisTarihi = bitis;
            talep.Urun.Bulunabilir = true;
            talep.Urun.Durum = "Müsait";

            await _context.SaveChangesAsync();
            return RedirectToAction("Detay", new { id });
        }

        public async Task<IActionResult> Detay(int id)
        {
            var talep = await _context.KiralamaTalepleri
                .Include(t => t.Urun).ThenInclude(u => u.Konum)
                .Include(t => t.Alici)
                .Include(t => t.Satici)
                .Include(t => t.KiralamaEkHizmetler).ThenInclude(kh => kh.EkHizmet)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (talep == null)
                return NotFound();

            return View(talep);
        }
        [HttpPost]
        public async Task<IActionResult> YorumYap(int id, int puan, string icerik)
        {
            var talep = await _context.KiralamaTalepleri
                .Include(t => t.Urun)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (talep == null) return NotFound();

            _context.Yorumlar.Add(new Yorum
            {
                YazanId = talep.AliciId,
                HedefId = talep.SaticiId,
                Puan = puan,
                Icerik = icerik,
                Tarih = DateTime.Now
            });

            talep.Durum = "Tamamlandi";
            talep.Urun.Bulunabilir = false;

            await _context.SaveChangesAsync();
            return RedirectToAction("Detay", new { id });
        }

        public async Task<IActionResult> SaticiOnayla(int id)
        {
            var talep = await _context.KiralamaTalepleri
                .Include(t => t.Urun)
                .Include(t => t.Satici)
                .Include(t => t.Alici)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (talep == null) return NotFound();

            talep.Durum = "Onaylandi";
            await _context.SaveChangesAsync();

            return RedirectToAction("SaticiPaneli");
        }

        [HttpGet]
        public async Task<IActionResult> Siparislerim()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null) return RedirectToAction("Login", "Auth");

            var kullanici = await _context.Kullanicilar
                .Include(k => k.AliciTalepleri).ThenInclude(t => t.Urun)
                .Include(k => k.SaticiTalepleri).ThenInclude(t => t.Urun)
                .Include(k => k.SaticiTalepleri).ThenInclude(t => t.Alici)
                .FirstOrDefaultAsync(k => k.Id == kullaniciId.Value);

            if (kullanici == null) return NotFound();

            return View(kullanici);
        }

        [HttpGet]
        public async Task<IActionResult> SaticiPaneli()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null) return RedirectToAction("Login", "Auth");

            var kullanici = await _context.Kullanicilar
                .Include(k => k.SaticiTalepleri)
                    .ThenInclude(t => t.Urun)
                        .ThenInclude(u => u.Konum)
                .Include(k => k.SaticiTalepleri)
                    .ThenInclude(t => t.Alici)
                .Include(k => k.AlinanYorumlar)
                .FirstOrDefaultAsync(k => k.Id == kullaniciId.Value);

            if (kullanici == null) return NotFound();

            return View(kullanici);
        }
        public async Task<IActionResult> Yonet(int id)
        {
            var talep = await _context.KiralamaTalepleri
                .Include(k => k.Urun)
                .ThenInclude(u => u.Konum)
                .Include(k => k.Alici)
                .Include(k => k.Satici)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (talep == null)
                return NotFound();

            // Giriş yapan kişi alıcı değilse erişimi engelle
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null || talep.AliciId != kullaniciId)
                return RedirectToAction("GirisYap", "Auth");

            return View(talep);
        }
        [HttpPost]
        public async Task<IActionResult> KilitAc(int id)
        {
            var talep = await _context.KiralamaTalepleri.FindAsync(id);
            if (talep != null)
            {
                talep.KilitAcikMi = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Yonet", new { id });
        }

        [HttpPost]
        public async Task<IActionResult> KilitKapat(int id)
        {
            var talep = await _context.KiralamaTalepleri.FindAsync(id);
            if (talep != null)
            {
                talep.KilitAcikMi = false;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Yonet", new { id });
        }

        // Diğer metotlar değiştirilecek...
    }
}
