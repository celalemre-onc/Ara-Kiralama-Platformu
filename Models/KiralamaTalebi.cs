namespace Proje406.Models
{
    public class KiralamaTalebi
    {
        public int Id { get; set; }

        public int UrunId { get; set; }
        public Urun Urun { get; set; } = null!;

        public int AliciId { get; set; }
        public Kullanici Alici { get; set; } = null!;

        public int SaticiId { get; set; }
        public Kullanici Satici { get; set; } = null!;

        public DateTime TalepTarihi { get; set; } = DateTime.Now;

        public string Durum { get; set; } = "Bekliyor";
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public decimal ToplamTutar { get; set; }
        public ICollection<KiralamaEkHizmet> KiralamaEkHizmetler { get; set; } = new List<KiralamaEkHizmet>();
        public bool KilitAcikMi { get; set; } = false;

        public string? TeslimGorselYolu { get; set; }
    }
}
