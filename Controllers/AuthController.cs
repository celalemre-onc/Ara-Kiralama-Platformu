using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Models;

namespace Proje406.Controllers
{
    public class AuthController : Controller
    {
        private readonly Proje406DBContext _context;
        private readonly IWebHostEnvironment _env;

        public AuthController(Proje406DBContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /Auth/Login
        public IActionResult Login() => View();

        // POST: /Auth/Login
        [HttpPost]
        public async Task<IActionResult> Login(Kullanici kullanici)
        {
            var mevcut = await _context.Kullanicilar
       .FirstOrDefaultAsync(k => k.Email == kullanici.Email && k.Sifre == kullanici.Sifre);

            if (mevcut != null)
            {
                HttpContext.Session.SetInt32("KullaniciId", mevcut.Id);
                HttpContext.Session.SetString("KullaniciEmail", mevcut.Email);
                HttpContext.Session.SetString("Rol", mevcut.Rol); // Rol oturuma ekleniyor

                // Rol kontrolü
                if (mevcut.Rol == "Admin")
                    return RedirectToAction("AdminIndex", "Admin");

                return RedirectToAction("Index", "Home");
            }

            ViewBag.Hata = "E-posta veya şifre hatalı";
            return View(kullanici);
        }

        // GET: /Auth/Register
        public IActionResult Register() => View();

        // POST: /Auth/Register
        [HttpPost]
        public async Task<IActionResult> Register(Kullanici kullanici)
        {
            if (!ModelState.IsValid) return View(kullanici);

            bool zatenVar = await _context.Kullanicilar.AnyAsync(k => k.Email == kullanici.Email);
            if (zatenVar)
            {
                ViewBag.Hata = "Bu e-posta adresi zaten kayıtlı.";
                return View(kullanici);
            }

            kullanici.KayitTarihi = DateTime.Now;
            kullanici.Rol = "Ogrenci";

            _context.Kullanicilar.Add(kullanici);
            await _context.SaveChangesAsync();

            HttpContext.Session.SetInt32("KullaniciId", kullanici.Id);
            HttpContext.Session.SetString("KullaniciEmail", kullanici.Email);

            return RedirectToAction("Index", "Home");
        }

        // GET: /Auth/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Auth");
        }

        // GET: /Auth/Profil
        public async Task<IActionResult> ProfilDuzenle()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null)
                return RedirectToAction("Login");

            var kullanici = await _context.Kullanicilar.FindAsync(kullaniciId);
            if (kullanici == null)
                return NotFound();

            return View(kullanici);
        }

        // POST: /Auth/Profil (Profil Güncelle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProfilDuzenle(Kullanici guncellenenKullanici, IFormFile? profilResmi)
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null || guncellenenKullanici.Id != kullaniciId)
                return Unauthorized();

            var mevcut = await _context.Kullanicilar.FindAsync(kullaniciId);
            if (mevcut == null) return NotFound();

            // Güncellenebilir alanlar
            if (!string.IsNullOrWhiteSpace(guncellenenKullanici.Isim)) mevcut.Isim = guncellenenKullanici.Isim;
            if (!string.IsNullOrWhiteSpace(guncellenenKullanici.Soyisim)) mevcut.Soyisim = guncellenenKullanici.Soyisim;
            if (!string.IsNullOrWhiteSpace(guncellenenKullanici.Email)) mevcut.Email = guncellenenKullanici.Email;
            if (!string.IsNullOrWhiteSpace(guncellenenKullanici.Telefon)) mevcut.Telefon = guncellenenKullanici.Telefon;
            
            if (!string.IsNullOrWhiteSpace(guncellenenKullanici.Hakkinda)) mevcut.Hakkinda = guncellenenKullanici.Hakkinda;

            

            // Profil resmi yüklendiyse
            if (profilResmi != null && profilResmi.Length > 0)
            {
                var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                Directory.CreateDirectory(uploads); // klasör yoksa oluştur

                var fileName = $"{Guid.NewGuid()}_{profilResmi.FileName}";
                var filePath = Path.Combine(uploads, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await profilResmi.CopyToAsync(stream);
                }

                mevcut.ProfilResmi = "/uploads/" + fileName;
            }

            await _context.SaveChangesAsync();
            ViewBag.Basarili = "Profiliniz başarıyla güncellendi.";
            return View(mevcut);
        }
        // Ürün Ekle - GET
        [HttpGet]
        public async Task<IActionResult> UrunEkle()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");

            if (kullaniciId == null)
                return RedirectToAction("Login");

            var kullanici = await _context.Kullanicilar.FindAsync(kullaniciId.Value);
            if (kullanici == null)
                return NotFound();

            if (!kullanici.EhliyetDogrulandiMi)
            {
                TempData["Hata"] = "Onaylanmamış hesaplar ilan veremez. Lütfen kimlik doğrulaması yapın.";
                return RedirectToAction("KimlikDogrula");
            }
            ViewBag.Konumlar = await _context.Konumlar.ToListAsync();
            return View();
        }

        // Ürün Ekle - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UrunEkle(Urun urun, IFormFile? ResimDosya)
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null)
                return RedirectToAction("Login");

            // Resim dosyası yüklüyse işlem yap
            if (ResimDosya != null && ResimDosya.Length > 0)
            {
                var uploadsPath = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsPath);

                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ResimDosya.FileName);
                var filePath = Path.Combine(uploadsPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ResimDosya.CopyToAsync(stream);
                }

                urun.ResimUrl = "/uploads/" + fileName;
            }

            urun.KullaniciId = kullaniciId.Value;
            urun.EklenmeTarihi = DateTime.Now;

            _context.Urunler.Add(urun);
            await _context.SaveChangesAsync();

            TempData["Basarili"] = "İlan başarıyla eklendi.";
            return RedirectToAction("Profil", "Auth");
        }
        public async Task<IActionResult> KullaniciProfili(int id)
        {
            var kullanici = await _context.Kullanicilar
                .Include(k => k.Urunler)
                .Include(k => k.AlinanYorumlar) // ✅ Yorumları dahil et!
                .ThenInclude(y => y.Yazan) // 👈 Yazan kişi dahil edildi
                .FirstOrDefaultAsync(k => k.Id == id);

            if (kullanici == null)
                return NotFound();

            return View("KullaniciProfili", kullanici);
        }

        public async Task<IActionResult> Profil()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null)
                return RedirectToAction("Login");

            var kullanici = await _context.Kullanicilar
                .Include(k => k.Urunler)
                .Include(k => k.AlinanYorumlar)
                .Include(k => k.SaticiTalepleri)
                .Include(k => k.AliciTalepleri) // 👈 BU KISIM EKSİKTİ
                .Include(u => u.KiralamaTalepleri)
                    .ThenInclude(t => t.Urun)   // Ürün bilgileri de gelsin
                .FirstOrDefaultAsync(k => k.Id == kullaniciId);

            if (kullanici == null)
                return NotFound();

            foreach (var urun in kullanici.Urunler)
            {
                urun.Bulunabilir = !_context.KiralamaTalepleri
                    .Any(kt => kt.UrunId == urun.Id && kt.Durum != "Tamamlandi");

            
            }

            return View(kullanici);
        }

        [HttpGet]
        public async Task<IActionResult> KimlikDogrula()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null) return RedirectToAction("Login");

            var kullanici = await _context.Kullanicilar.FindAsync(kullaniciId);
            return View(kullanici);
        }

        // POST: /Auth/KimlikDogrula
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KimlikDogrula(IFormFile KimlikDosyasi)
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null || KimlikDosyasi == null || KimlikDosyasi.Length == 0)
                return RedirectToAction("Login");

            var kullanici = await _context.Kullanicilar.FindAsync(kullaniciId);
            if (kullanici == null) return NotFound();

            var uploadPath = Path.Combine(_env.WebRootPath, "uploads", "kimlikler");
            Directory.CreateDirectory(uploadPath);

            var fileName = $"{Guid.NewGuid()}_{KimlikDosyasi.FileName}";
            var filePath = Path.Combine(uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await KimlikDosyasi.CopyToAsync(stream);
            }

            kullanici.EhliyetBelgesiUrl = "/uploads/kimlikler/" + fileName;
            kullanici.EhliyetYuklemeTarihi = DateTime.Now;
            kullanici.EhliyetDogrulandiMi = false; // admin onayını bekliyor

            await _context.SaveChangesAsync();
            ViewBag.Basarili = "Belgeniz başarıyla yüklendi. Yönetici onayını bekliyor.";
            return View(kullanici);
        }
        
    }

}
