using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Pricing;

namespace HaliSaha.Tests;

public class FiyatHesaplayiciTests
{
    private readonly FiyatHesaplayici _fiyat = FiyatHesaplayici.Varsayilan();
    private static readonly Musteri Normal = new() { Ad = "A", Soyad = "B", Telefon = "05320000001" };

    [Fact]
    public void Hafta_Ici_Yogun_Saat_Yuzde20_Zamli()
    {
        var saha = new AcikSaha { Ad = "S", SaatlikUcret = 800 };
        var carsamba19 = new DateTime(2026, 12, 16, 19, 0, 0);
        Assert.Equal(DayOfWeek.Wednesday, carsamba19.DayOfWeek);

        var sonuc = _fiyat.Hesapla(saha, Normal, carsamba19, carsamba19.AddHours(1));

        Assert.Equal(960m, sonuc.Toplam);
        Assert.Contains("Yoğun saat (%20 zam)", sonuc.UygulananKurallar);
    }

    [Fact]
    public void Hafta_Sonu_Yuzde25_Zamli()
    {
        var saha = new AcikSaha { Ad = "S", SaatlikUcret = 800 };
        var cumartesi = new DateTime(2026, 12, 19, 11, 0, 0);

        var sonuc = _fiyat.Hesapla(saha, Normal, cumartesi, cumartesi.AddHours(1));

        Assert.Equal(1000m, sonuc.Toplam);
    }

    [Fact]
    public void Kapali_Saha_Ve_Abone_Kurallari_Birlikte_Uygulanir()
    {
        var saha = new KapaliSaha { Ad = "K", SaatlikUcret = 1000 };
        var abone = new Musteri { Ad = "A", Soyad = "B", Telefon = "05320000002", Tip = MusteriTipi.Abone };
        var t = new DateTime(2026, 12, 16, 19, 0, 0);

        // 1000 x 1,20 (kapalı) x 1,20 (yoğun) x 0,90 (abone) = 1296 → 5 TL'ye yuvarlanır
        var sonuc = _fiyat.Hesapla(saha, abone, t, t.AddHours(1));

        Assert.Equal(1295m, sonuc.Toplam);
        Assert.Equal(3, sonuc.UygulananKurallar.Count);
    }

    [Fact]
    public void Gunduz_Indirimi_Ve_Takim_Indirimi()
    {
        var saha = new AcikSaha { Ad = "S", SaatlikUcret = 800 };
        var takim = new Musteri { Ad = "A", Soyad = "B", Telefon = "05320000003", Tip = MusteriTipi.Takim };
        var t = new DateTime(2026, 12, 16, 10, 0, 0);

        var sonuc = _fiyat.Hesapla(saha, takim, t, t.AddHours(1));

        Assert.Equal(580m, sonuc.Toplam); // 800 x 0,85 x 0,85 = 578 → 580
    }

    [Fact]
    public void Kural_Gecisinde_Dilim_Bazli_Hesaplanir()
    {
        // 16:30-17:30: ilk yarım saat gündüz indirimli, ikinci yarım saat standart.
        var saha = new AcikSaha { Ad = "S", SaatlikUcret = 800 };
        var t = new DateTime(2026, 12, 16, 16, 30, 0);

        var sonuc = _fiyat.Hesapla(saha, Normal, t, t.AddHours(1));

        Assert.Equal(740m, sonuc.Toplam); // 400x0,85 + 400 = 740
    }

    [Fact]
    public void Bitis_Baslangictan_Once_Ise_Hata()
    {
        var saha = new AcikSaha { Ad = "S", SaatlikUcret = 800 };
        var t = new DateTime(2026, 12, 16, 19, 0, 0);

        Assert.Throws<HaliSaha.Core.Exceptions.DogrulamaException>(() => _fiyat.Hesapla(saha, Normal, t, t));
    }
}
