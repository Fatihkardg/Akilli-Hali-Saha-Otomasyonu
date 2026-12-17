using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Exceptions;
using HaliSaha.Core.Helpers;

namespace HaliSaha.Tests;

public class VarlikKurallariTests
{
    [Theory]
    [InlineData("0532 123 45 67", "05321234567")]
    [InlineData("5321234567", "05321234567")]
    [InlineData("+90 532 123 45 67", "05321234567")]
    [InlineData("(0532) 123-45-67", "05321234567")]
    public void Telefon_Normallestirilir(string girdi, string beklenen) =>
        Assert.Equal(beklenen, TelefonYardimcisi.Normallestir(girdi));

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("02121234567")] // sabit hat
    [InlineData("abc")]
    public void Gecersiz_Telefon_Reddedilir(string girdi) =>
        Assert.Throws<DogrulamaException>(() => TelefonYardimcisi.Normallestir(girdi));

    [Fact]
    public void Musteri_Ad_Bos_Olamaz() =>
        Assert.Throws<DogrulamaException>(() => new Musteri { Ad = "  " });

    [Fact]
    public void Musteri_Eposta_Bos_Olabilir_Ama_Gecersiz_Olamaz()
    {
        var m = new Musteri { Eposta = "" };
        Assert.Null(m.Eposta);
        Assert.Throws<DogrulamaException>(() => m.Eposta = "bu-bir-eposta-degil");
    }

    [Fact]
    public void Saha_Kapasite_Ve_Ucret_Dogrulanir()
    {
        var s = new AcikSaha();
        Assert.Throws<DogrulamaException>(() => s.Kapasite = 20);
        Assert.Throws<DogrulamaException>(() => s.SaatlikUcret = 0);
    }

    [Fact]
    public void Saha_Turleri_Polimorfik_Davranir()
    {
        Saha acik = new AcikSaha();
        Saha kapali = new KapaliSaha();
        Assert.Equal("Açık", acik.Tur);
        Assert.Equal("Kapalı", kapali.Tur);
        Assert.Equal(1m, acik.TurCarpani);
        Assert.Equal(1.20m, kapali.TurCarpani);
    }

    [Fact]
    public void Urun_Stok_Negatif_Olamaz()
    {
        var u = new Urun { Ad = "Su", Stok = 2 };
        Assert.Throws<StokYetersizException>(() => u.StokDus(3));
        Assert.Throws<DogrulamaException>(() => u.Stok = -1);
    }
}

public class VarlikServisiTests : IDisposable
{
    private readonly TestOrtami _o = new();
    public void Dispose() => _o.Dispose();

    [Fact]
    public void Ayni_Telefonla_Ikinci_Musteri_Eklenemez()
    {
        var kopya = new Musteri { Ad = "Başka", Soyad = "Kişi", Telefon = "0532 111 22 33" };
        Assert.Throws<DogrulamaException>(() => _o.Musteriler.Kaydet(kopya));
    }

    [Fact]
    public void Musteri_Guncellenebilir()
    {
        var m = _o.Musteriler.Getir(_o.Musteri.Id);
        m.Tip = MusteriTipi.Abone;
        m.Notlar = "Düzenli gelir";
        _o.Musteriler.Kaydet(m);

        var okunan = _o.Musteriler.Getir(m.Id);
        Assert.Equal(MusteriTipi.Abone, okunan.Tip);
        Assert.Equal("Düzenli gelir", okunan.Notlar);
    }

    [Fact]
    public void Rezervasyonu_Olan_Musteri_Silinemez_Olmayan_Silinir()
    {
        var yarin = SabitZaman.Simdi.Date.AddDays(1).AddHours(12);
        _o.Rezervasyonlar.Olustur(_o.Istek(yarin));
        Assert.Throws<IsKuraliException>(() => _o.Musteriler.Sil(_o.Musteri.Id));

        var tek = new Musteri { Ad = "Tek", Soyad = "Başına", Telefon = "05329998877" };
        _o.Musteriler.Kaydet(tek);
        _o.Musteriler.Sil(tek.Id);
        Assert.DoesNotContain(_o.Musteriler.Listele(), m => m.Id == tek.Id);
    }

    [Fact]
    public void Saha_Turu_Veritabanindan_Dogru_Tipte_Okunur()
    {
        var liste = _o.Sahalar.Listele();
        Assert.IsType<AcikSaha>(liste.Single(s => s.Ad == "Açık 1"));
        Assert.IsType<KapaliSaha>(liste.Single(s => s.Ad == "Kapalı 1"));
    }

    [Fact]
    public void Satisi_Olan_Urun_Silinemez()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(SabitZaman.Simdi.Date.AddDays(1).AddHours(12)));
        _o.Rezervasyonlar.KalemEkle(r.Id, _o.Su.Id, 1);
        Assert.Throws<IsKuraliException>(() => _o.Urunler.Sil(_o.Su.Id));
    }

    [Fact]
    public void Rapor_Ozeti_Tahsilat_Ve_Alacagi_Hesaplar()
    {
        var bugun = SabitZaman.Simdi.Date;
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(bugun.AddHours(19)));  // 960 TL
        _o.Rezervasyonlar.OdemeEkle(r.Id, 360m, OdemeYontemi.Nakit);

        var ozet = _o.Raporlar.Ozet();

        Assert.Equal(1, ozet.BugunRezervasyon);
        Assert.Equal(1, ozet.BugunKalanRezervasyon);
        Assert.Equal(360m, ozet.BugunTahsilat);
        Assert.Equal(960m - 360m, ozet.BekleyenAlacak);
    }

    [Fact]
    public void Saha_Doluluk_Orani_Hesaplanir()
    {
        var yarin = SabitZaman.Simdi.Date.AddDays(1);
        _o.Rezervasyonlar.Olustur(_o.Istek(yarin.AddHours(18), 120));  // 2 saat

        var doluluk = _o.Raporlar.SahaDoluluk(yarin, yarin).Single(d => d.SahaAdi == "Açık 1");

        Assert.Equal(2, doluluk.RezerveSaat);
        Assert.Equal(15, doluluk.MusaitSaat);       // 09:00-24:00
        Assert.Equal(13.3, doluluk.DolulukYuzdesi); // 2 / 15
    }
}
