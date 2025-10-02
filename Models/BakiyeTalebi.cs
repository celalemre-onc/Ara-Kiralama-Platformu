using System.ComponentModel.DataAnnotations;

namespace Proje406.Models
{
    public class BakiyeTalebi
    {
        public int Id { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici Kullanici { get; set; } = null!;

        [Required]
        [Range(1, double.MaxValue, ErrorMessage = "Tutar geçerli olmalıdır.")]
        public decimal Tutar { get; set; }

        public string? DekontResmiUrl { get; set; }

        public DateTime TalepTarihi { get; set; } = DateTime.Now;

        public bool OnaylandiMi { get; set; } = false;

        public DateTime? OnayTarihi { get; set; }

        // ✅ EKLENENLER:
        public string Tip { get; set; } = "Yükleme"; // 
        public string Aciklama { get; set; } = "";   // 
    }
}
