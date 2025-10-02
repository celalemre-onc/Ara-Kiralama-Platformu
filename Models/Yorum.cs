using System.ComponentModel.DataAnnotations;

namespace Proje406.Models
{
    public class Yorum
    {
        public int Id { get; set; }

        public int YazanId { get; set; }
        public Kullanici Yazan { get; set; } = null!;

        public int HedefId { get; set; }
        public Kullanici Hedef { get; set; } = null!;

        [Range(1, 5)]
        public int Puan { get; set; }

        public string Icerik { get; set; } = string.Empty;

        public DateTime Tarih { get; set; } = DateTime.Now;
    }
}
