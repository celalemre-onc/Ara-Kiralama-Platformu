using Microsoft.EntityFrameworkCore;
using Proje406.Models;

namespace Proje406.Data
{
    public class Proje406DBContext : DbContext
    {
        public Proje406DBContext(DbContextOptions<Proje406DBContext> options) : base(options)
        {
        }
        public DbSet<Kullanici> Kullanicilar { get; set; }
        public DbSet<Urun> Urunler { get; set; }
        public DbSet<KiralamaTalebi> KiralamaTalepleri { get; set; }
        public DbSet<Yorum> Yorumlar { get; set; }
        public DbSet<Mesaj> Mesajlar { get; set; }
        public DbSet<BakiyeTalebi> BakiyeTalepleri { get; set; }
        public DbSet<Konum> Konumlar { get; set; }
        public DbSet<EkHizmet> EkHizmetler { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Yorum>()
                .HasOne(y => y.Yazan)
                .WithMany(k => k.YapilanYorumlar)
                .HasForeignKey(y => y.YazanId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Yorum>()
                .HasOne(y => y.Hedef)
                .WithMany(k => k.AlinanYorumlar)
                .HasForeignKey(y => y.HedefId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Mesaj>()
               .HasOne(m => m.Gonderen)
               .WithMany(k => k.GonderilenMesajlar)
               .HasForeignKey(m => m.GonderenId)
               .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<KiralamaEkHizmet>()
            .HasOne(k => k.KiralamaTalebi)
            .WithMany(t => t.KiralamaEkHizmetler)
            .HasForeignKey(k => k.KiralamaTalebiId);

            modelBuilder.Entity<KiralamaEkHizmet>()
                .HasOne(k => k.EkHizmet)
                .WithMany()
                .HasForeignKey(k => k.EkHizmetId);

            modelBuilder.Entity<Mesaj>()
                .HasOne(m => m.Alici)
                .WithMany(k => k.AlinanMesajlar)
                .HasForeignKey(m => m.AliciId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Konum>().HasData(
         new Konum { Id = 1, Ad = "Güney Kampüs", Enlem = 35.142294, Boylam = 33.900658 },
         new Konum { Id = 2, Ad = "Kuzey Kampüs", Enlem = 35.146666, Boylam = 33.908627 },
         new Konum { Id = 3, Ad = "Güney Yurt", Enlem = 35.139909, Boylam = 33.907165 },
         new Konum { Id = 4, Ad = "Kuzey Yurt", Enlem = 35.149148, Boylam = 33.905559 }
         );
            modelBuilder.Entity<EkHizmet>().HasData(
       new EkHizmet { Id = 1, HizmetAdi = "Çocuk Koltuğu", Fiyat = 50 },
       new EkHizmet { Id = 2, HizmetAdi = "Navigasyon", Fiyat = 40 },
       new EkHizmet { Id = 3, HizmetAdi = "Kasko Sigortası", Fiyat = 100 },
       new EkHizmet { Id = 4, HizmetAdi = "Sınırsız KM", Fiyat = 75 }
   );
            modelBuilder.Entity<KiralamaTalebi>()
           .HasOne(t => t.Alici)
           .WithMany(k => k.AliciTalepleri) // Kullanici modelinde bunu tanımlayacağız
           .HasForeignKey(t => t.AliciId)
           .OnDelete(DeleteBehavior.Restrict);

            // Kullanıcı → Satıcı olarak ilişki
            modelBuilder.Entity<KiralamaTalebi>()
                .HasOne(t => t.Satici)
                .WithMany(k => k.SaticiTalepleri) // Kullanici modelinde bunu da tanımlayacağız
                .HasForeignKey(t => t.SaticiId)
                .OnDelete(DeleteBehavior.Restrict);

        }
    }
}
