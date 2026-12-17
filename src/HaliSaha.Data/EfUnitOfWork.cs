using HaliSaha.Core.Entities;
using HaliSaha.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data;

internal sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly HaliSahaDbContext _baglam;

    public EfUnitOfWork(HaliSahaDbContext baglam)
    {
        _baglam = baglam;

        Musteriler = new EfRepository<Musteri>(baglam);
        Sahalar = new EfRepository<Saha>(baglam);
        Urunler = new EfRepository<Urun>(baglam);
        Kalemler = new EfRepository<RezervasyonKalemi>(baglam, q => q.Include(k => k.Urun));

        // Rezervasyon ile birlikte saha, müşteri, ürün kalemleri ve ödemeler de yüklenir.
        Rezervasyonlar = new EfRepository<Rezervasyon>(baglam, q => q
            .Include(r => r.Saha)
            .Include(r => r.Musteri)
            .Include(r => r.Kalemler).ThenInclude(k => k.Urun)
            .Include(r => r.Odemeler));

        Odemeler = new EfRepository<Odeme>(baglam, q => q
            .Include(o => o.Rezervasyon).ThenInclude(r => r!.Musteri)
            .Include(o => o.Rezervasyon).ThenInclude(r => r!.Saha));
    }

    public IRepository<Musteri> Musteriler { get; }
    public IRepository<Saha> Sahalar { get; }
    public IRepository<Urun> Urunler { get; }
    public IRepository<Rezervasyon> Rezervasyonlar { get; }
    public IRepository<RezervasyonKalemi> Kalemler { get; }
    public IRepository<Odeme> Odemeler { get; }

    public void Kaydet() => _baglam.SaveChanges();

    public void Dispose() => _baglam.Dispose();
}

public sealed class EfUnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly DbContextOptions<HaliSahaDbContext> _secenekler;

    public EfUnitOfWorkFactory(DbContextOptions<HaliSahaDbContext> secenekler) => _secenekler = secenekler;

    public IUnitOfWork Olustur() => new EfUnitOfWork(new HaliSahaDbContext(_secenekler));

    /// <summary>SQLite dosyası için fabrika oluşturur.</summary>
    public static EfUnitOfWorkFactory SqliteIle(string dosyaYolu)
    {
        var secenekler = new DbContextOptionsBuilder<HaliSahaDbContext>()
            .UseSqlite($"Data Source={dosyaYolu}")
            .Options;
        return new EfUnitOfWorkFactory(secenekler);
    }

    public HaliSahaDbContext BaglamOlustur() => new(_secenekler);
}
