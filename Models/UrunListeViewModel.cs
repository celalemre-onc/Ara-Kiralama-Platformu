namespace Proje406.Models
{
    public class UrunListeViewModel
    {
        public List<Urun> Urunler { get; set; } = new();

        public List<string> Kategoriler { get; set; } = new();
        public List<string> Durumlar { get; set; } = new();
        public List<string> Konumlar { get; set; } = new();

        public string? SeciliKategori { get; set; }
        public List<string> SeciliDurumlar { get; set; } = new();
        public string? SeciliKonum { get; set; }

        public decimal? MinFiyat { get; set; }
        public decimal? MaxFiyat { get; set; }

        public string? SeciliTarih { get; set; }
    }
}
