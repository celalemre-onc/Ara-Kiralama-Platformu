using System.ComponentModel.DataAnnotations;

namespace Proje406.Models
{
    public class Konum
    {
        public int Id { get; set; }

        [Required]
        public string Ad { get; set; } = string.Empty;  // Örn: Kuzey Kampüs

        [Required]
        public double Enlem { get; set; }   // Latitude

        [Required]
        public double Boylam { get; set; }  // Longitude

        public ICollection<Urun> Urunler { get; set; } = new List<Urun>();
    }
}
