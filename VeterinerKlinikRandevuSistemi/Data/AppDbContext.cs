using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Data
{
    // Identity tablolarını (kullanıcı, rol...) da içeren veritabanı bağlamı.
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Hayvan> Hayvanlar => Set<Hayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Klinik> Klinikler => Set<Klinik>();
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
        public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
        public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();
        public DbSet<Randevu> Randevular => Set<Randevu>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Identity tabloları için gerekli

            // Üye silinirse hayvanları da silinir.
            builder.Entity<Hayvan>()
                .HasOne(h => h.Sahip)
                .WithMany(u => u.Hayvanlar)
                .HasForeignKey(h => h.SahipId)
                .OnDelete(DeleteBehavior.Cascade);

            // Hayvan silinirse aşı kayıtları da silinir.
            builder.Entity<AsiKaydi>()
                .HasOne(a => a.Hayvan)
                .WithMany(h => h.AsiKayitlari)
                .HasForeignKey(a => a.HayvanId)
                .OnDelete(DeleteBehavior.Cascade);

            // Randevu ve muayene geçmişi olan bir hayvan silinemez.
            builder.Entity<Randevu>()
                .HasOne(r => r.Hayvan)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HayvanId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
