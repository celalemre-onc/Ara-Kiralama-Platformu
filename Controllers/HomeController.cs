using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Models;


namespace Proje406.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly Proje406DBContext _context;

        public HomeController(ILogger<HomeController> logger, Proje406DBContext context)
        {
            _logger = logger;
            _context = context;
        }

        // Anasayfa (Arama destekli)
        public async Task<IActionResult> Index(string? arama)
        {
            var urunlerQuery = _context.Urunler
                .Include(u => u.Konum)
                .Where(u => u.Bulunabilir); // ? sadece aktif ilanlar

            if (!string.IsNullOrEmpty(arama))
            {
                urunlerQuery = urunlerQuery
                    .Where(u => u.Isim.Contains(arama) || u.Aciklama.Contains(arama));
            }

            var urunler = await urunlerQuery
                .OrderByDescending(u => u.EklenmeTarihi) // ? en yeni ilanlar
                .Take(4) // ? en fazla 4 ilan
                .ToListAsync();

            ViewBag.Arama = arama;
            return View(urunler);
        }

        public IActionResult Hakkimizda()
        {
            return View();
        }
        public IActionResult NasilCalisir()
        {
            return View();
        }
        public IActionResult Categories()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
