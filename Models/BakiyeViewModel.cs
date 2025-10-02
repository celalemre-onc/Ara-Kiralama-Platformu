namespace Proje406.Models
{
    public class BakiyeIslem
    {
        public decimal Tutar { get; set; }
        public string Tip { get; set; } = "Yükleme"; // ✅ EKLENDİ
        public string Durum { get; set; } = "İnceleniyor";
        public string Aciklama { get; set; } = "Bakiye Yükleme";
        public DateTime Tarih { get; set; }
    }
    public class BakiyeViewModel
    {
        public decimal Bakiye { get; set; }
        public DateTime SonGuncelleme { get; set; }
        public List<BakiyeIslem> Gecmis { get; set; } = new();
    }
}
