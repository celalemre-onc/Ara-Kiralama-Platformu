namespace Proje406.Models
{
    public class KiralamaEkHizmet
    {
        public int Id { get; set; }

        public int KiralamaTalebiId { get; set; }
        public KiralamaTalebi KiralamaTalebi { get; set; } = null!;

        public int EkHizmetId { get; set; }
        public EkHizmet EkHizmet { get; set; } = null!;
    }
}
