using System.ComponentModel.DataAnnotations;

namespace Proje406.Models
{
    public class Urun
    {
        public int Id { get; set; }

        [Required]
        public string Isim { get; set; } = string.Empty;

        [Required]
        public string Kategori { get; set; } = string.Empty;

        public string Aciklama { get; set; } = string.Empty;

        public decimal Fiyat { get; set; }

        public string Durum { get; set; } = string.Empty;

        public bool Bulunabilir { get; set; } = true;

        public int KonumId { get; set; }
        public Konum Konum { get; set; } = null!;


        public string? ResimUrl { get; set; }

        public DateTime EklenmeTarihi { get; set; } = DateTime.Now;

        public int KullaniciId { get; set; }
        public Kullanici Kullanici { get; set; } = null!;

        public ICollection<KiralamaTalebi> KiralamaTalepleri { get; set; } = new List<KiralamaTalebi>();
    }
}
