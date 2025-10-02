using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Proje406.Data;
using Proje406.Hubs;
using Proje406.Models;

namespace Proje406.Controllers
{
    public class ChatController : Controller
    {
        private readonly Proje406DBContext _context;

        public ChatController(Proje406DBContext context)
        {
            _context = context;
        }

        public IActionResult Sohbet(int aliciId)
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null)
                return RedirectToAction("Login", "Auth");

            // ❗ Doğru id kullanılmalı
            var alici = _context.Kullanicilar.FirstOrDefault(k => k.Id == aliciId);
            if (alici == null)
                return NotFound();

            var mesajlar = _context.Mesajlar
                .Include(m => m.Gonderen)
                .Include(m => m.Alici)
                .Where(m =>
                    (m.GonderenId == kullaniciId && m.AliciId == aliciId) ||
                    (m.GonderenId == aliciId && m.AliciId == kullaniciId))
                .OrderBy(m => m.GonderilmeTarihi)
                .ToList();

            ViewBag.AliciId = aliciId;
            ViewBag.Alici = alici;

            return View(mesajlar);
        }

        [HttpPost]
        public async Task<IActionResult> MesajGonder([FromBody] MesajGirisModel model, [FromServices] IHubContext<ChatHub> hubContext)
        {
            var gonderenId = HttpContext.Session.GetInt32("KullaniciId");
            if (gonderenId == null) return Unauthorized();

            var mesaj = new Mesaj
            {
                GonderenId = gonderenId.Value,
                AliciId = model.AliciId,
                Icerik = model.Icerik,
                GonderilmeTarihi = DateTime.Now,
                OkunduMu = false
            };

            _context.Mesajlar.Add(mesaj);
            await _context.SaveChangesAsync();

            // SignalR yayını
            string grupAdi = string.Compare(gonderenId.ToString(), model.AliciId.ToString()) < 0
                ? $"{gonderenId}-{model.AliciId}"
                : $"{model.AliciId}-{gonderenId}";

            await hubContext.Clients.Group(grupAdi).SendAsync("YeniMesaj", gonderenId.ToString(), model.Icerik);

            return Ok();
        }

        public async Task<IActionResult> TumMesajlar()
        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null)
                return RedirectToAction("Login", "Auth");

            var mesajlar = await _context.Mesajlar
                .Include(m => m.Gonderen)
                .Include(m => m.Alici)
                .Where(m => m.GonderenId == kullaniciId || m.AliciId == kullaniciId)
                .OrderByDescending(m => m.GonderilmeTarihi)
                .ToListAsync();

            var kisiler = mesajlar
                .Select(m => m.GonderenId == kullaniciId ? m.Alici : m.Gonderen)
                .Distinct()
                .ToList();

            return View(kisiler);
        }
    }
}
