using HaliSaha.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data;

public class HaliSahaDbContext : DbContext
{
    public HaliSahaDbContext(DbContextOptions<HaliSahaDbContext> options) : base(options) { }

    public DbSet<Musteri> Musteriler => Set<Musteri>();
    public DbSet<Saha> Sahalar => Set<Saha>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();
    public DbSet<RezervasyonKalemi> RezervasyonKalemleri => Set<RezervasyonKalemi>();
    public DbSet<Odeme> Odemeler => Set<Odeme>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Musteri>(e =>
        {
            e.ToTable("Musteriler");
            e.Property(x => x.Ad).HasMaxLength(40).IsRequired();
            e.Property(x => x.Soyad).HasMaxLength(40).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(11).IsRequired();
            e.Property(x => x.Eposta).HasMaxLength(100);
            e.HasIndex(x => x.Telefon).IsUnique();
        });

        // Kalıtım: Açık/Kapalı saha tek tabloda (TPH), "SahaTuru" sütunuyla ayrışır.
        mb.Entity<Saha>(e =>
        {
            e.ToTable("Sahalar");
            e.HasDiscriminator<string>("SahaTuru")
                .HasValue<AcikSaha>("Acik")
                .HasValue<KapaliSaha>("Kapali");
            e.Property(x => x.Ad).HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.Ad).IsUnique();
        });

        mb.Entity<Urun>(e =>
        {
            e.ToTable("Urunler");
            e.Property(x => x.Ad).HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.Ad).IsUnique();
        });

        mb.Entity<Rezervasyon>(e =>
        {
            e.ToTable("Rezervasyonlar");
            e.HasOne(x => x.Saha).WithMany(s => s.Rezervasyonlar)
                .HasForeignKey(x => x.SahaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Musteri).WithMany(m => m.Rezervasyonlar)
                .HasForeignKey(x => x.MusteriId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.SahaId, x.Baslangic });
            e.Property(x => x.Notlar).HasMaxLength(500);
        });

        mb.Entity<RezervasyonKalemi>(e =>
        {
            e.ToTable("RezervasyonKalemleri");
            e.HasOne(x => x.Rezervasyon).WithMany(r => r.Kalemler)
                .HasForeignKey(x => x.RezervasyonId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Urun).WithMany()
                .HasForeignKey(x => x.UrunId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Odeme>(e =>
        {
            e.ToTable("Odemeler");
            e.HasOne(x => x.Rezervasyon).WithMany(r => r.Odemeler)
                .HasForeignKey(x => x.RezervasyonId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Aciklama).HasMaxLength(200);
        });
    }
}
