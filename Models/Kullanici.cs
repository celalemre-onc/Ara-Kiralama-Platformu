using System.ComponentModel.DataAnnotations;

namespace Proje406.Models
{
    public class Kullanici
    {
        public int Id { get; set; }

        [Required]
        public string Isim { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string TcNo { get; set; } = string.Empty;

        [Required]
        public string Sifre { get; set; } = string.Empty;

        [Required]
        public string Rol { get; set; } = "Kullanici";

        public DateTime KayitTarihi { get; set; } = DateTime.Now;
        public string? Soyisim { get; set; }
        public string? Telefon { get; set; }
        public string? ProfilResmi { get; set; } // Profil resmi dosya adı veya URL
        public string? Hakkinda { get; set; }
        public bool EhliyetDogrulandiMi { get; set; } = false; // admin onayladı mı?
        public string? EhliyetBelgesiUrl { get; set; } // yüklenen belge
        public DateTime? EhliyetYuklemeTarihi { get; set; } // belge ne zaman yüklendi
        public ICollection<Urun> Urunler { get; set; } = new List<Urun>();
        public decimal Bakiye { get; set; } = 0; // varsayılan sıfır
        public ICollection<KiralamaTalebi> AliciTalepleri { get; set; } = new List<KiralamaTalebi>();
        public ICollection<KiralamaTalebi> SaticiTalepleri { get; set; } = new List<KiralamaTalebi>();
        public ICollection<KiralamaTalebi> KiralamaTalepleri { get; set; } = new List<KiralamaTalebi>();
        public ICollection<BakiyeTalebi> BakiyeTalepleri { get; set; } = new List<BakiyeTalebi>();
        public ICollection<Yorum> YapilanYorumlar { get; set; } = new List<Yorum>();
        public ICollection<Yorum> AlinanYorumlar { get; set; } = new List<Yorum>();
        public ICollection<Mesaj> GonderilenMesajlar { get; set; } = new List<Mesaj>();
        public ICollection<Mesaj> AlinanMesajlar { get; set; } = new List<Mesaj>();
    }
}
