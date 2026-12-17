using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Pricing;
using HaliSaha.Core.Services;
using HaliSaha.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Tests;

/// <summary>Testlerde "şu an" sabit tutulur: 16 Aralık 2026 Çarşamba 10:00.</summary>
public sealed class SabitZaman : TimeProvider
{
    public static readonly DateTime Simdi = new(2026, 12, 16, 10, 0, 0);
    public override DateTimeOffset GetUtcNow() => new(Simdi, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Her test için bellek içi SQLite veritabanı kurar (gerçek EF Core + gerçek SQL).</summary>
public sealed class TestOrtami : IDisposable
{
    private readonly SqliteConnection _baglanti;

    public EfUnitOfWorkFactory Fabrika { get; }
    public RezervasyonServisi Rezervasyonlar { get; }
    public MusteriServisi Musteriler { get; }
    public SahaServisi Sahalar { get; }
    public UrunServisi Urunler { get; }
    public RaporServisi Raporlar { get; }

    public Saha AcikSaha { get; }
    public Saha KapaliSaha { get; }
    public Musteri Musteri { get; }
    public Urun Su { get; }

    public TestOrtami()
    {
        _baglanti = new SqliteConnection("DataSource=:memory:");
        _baglanti.Open();
        var secenekler = new DbContextOptionsBuilder<HaliSahaDbContext>().UseSqlite(_baglanti).Options;
        Fabrika = new EfUnitOfWorkFactory(secenekler);
        VeritabaniBaslatici.Baslat(Fabrika, ornekVeriYukle: false);

        var zaman = new SabitZaman();
        Rezervasyonlar = new RezervasyonServisi(Fabrika, FiyatHesaplayici.Varsayilan(), zaman);
        Musteriler = new MusteriServisi(Fabrika);
        Sahalar = new SahaServisi(Fabrika);
        Urunler = new UrunServisi(Fabrika);
        Raporlar = new RaporServisi(Fabrika, zaman);

        AcikSaha = new AcikSaha { Ad = "Açık 1", Kapasite = 7, SaatlikUcret = 800 };
        KapaliSaha = new KapaliSaha { Ad = "Kapalı 1", Kapasite = 6, SaatlikUcret = 1000 };
        Sahalar.Kaydet(AcikSaha);
        Sahalar.Kaydet(KapaliSaha);

        Musteri = new Musteri { Ad = "Ali", Soyad = "Veli", Telefon = "05321112233" };
        Musteriler.Kaydet(Musteri);

        Su = new Urun { Ad = "Su", Fiyat = 10, Stok = 10, Kategori = UrunKategorisi.Icecek };
        Urunler.Kaydet(Su);
    }

    public HaliSaha.Core.Models.RezervasyonIstegi Istek(DateTime baslangic, int sureDakika = 60, Saha? saha = null) => new()
    {
        SahaId = (saha ?? AcikSaha).Id,
        MusteriId = Musteri.Id,
        Baslangic = baslangic,
        Bitis = baslangic.AddMinutes(sureDakika),
        Durum = RezervasyonDurumu.Onaylandi
    };

    public void Dispose() => _baglanti.Dispose();
}
