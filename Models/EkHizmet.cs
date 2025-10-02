namespace Proje406.Models
{
    public class EkHizmet
    {
        public int Id { get; set; }

        public string HizmetAdi { get; set; } = string.Empty;
        public decimal Fiyat { get; set; }

        public int? UrunId { get; set; }
        public Urun? Urun { get; set; }
    }
}
