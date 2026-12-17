using HaliSaha.Core.Enums;
using HaliSaha.Core.Exceptions;

namespace HaliSaha.Tests;

public class RezervasyonServisiTests : IDisposable
{
    private readonly TestOrtami _o = new();
    private static readonly DateTime Yarin19 = SabitZaman.Simdi.Date.AddDays(1).AddHours(19);

    public void Dispose() => _o.Dispose();

    [Fact]
    public void Gecerli_Rezervasyon_Olusur_Ve_Fiyat_Hesaplanir()
    {
        var satir = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));

        Assert.True(satir.Id > 0);
        Assert.Equal(960m, satir.SahaUcreti);
        Assert.Equal("Açık 1", satir.SahaAdi);
        Assert.Equal("Ali Veli", satir.MusteriAdSoyad);
    }

    [Fact]
    public void Ayni_Sahada_Cakisan_Rezervasyon_Reddedilir()
    {
        _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19, 120));

        var hata = Assert.Throws<RezervasyonCakismaException>(() =>
            _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19.AddMinutes(60))));
        Assert.Contains("Açık 1", hata.Message);
    }

    [Fact]
    public void Ardisik_Rezervasyonlar_Cakisma_Sayilmaz()
    {
        _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        var ikinci = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19.AddHours(1)));
        Assert.True(ikinci.Id > 0);
    }

    [Fact]
    public void Farkli_Sahada_Ayni_Saat_Serbesttir()
    {
        _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        var kapali = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19, saha: _o.KapaliSaha));
        Assert.True(kapali.Id > 0);
    }

    [Fact]
    public void Iptal_Edilen_Rezervasyonun_Saati_Tekrar_Alinabilir()
    {
        var ilk = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        _o.Rezervasyonlar.DurumDegistir(ilk.Id, RezervasyonDurumu.Iptal);

        var yeni = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        Assert.True(yeni.Id > ilk.Id);
    }

    [Fact]
    public void Iptal_Edilmis_Rezervasyon_Cakisma_Varsa_Geri_Acilamaz()
    {
        var ilk = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        _o.Rezervasyonlar.DurumDegistir(ilk.Id, RezervasyonDurumu.Iptal);
        _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));

        Assert.Throws<RezervasyonCakismaException>(() =>
            _o.Rezervasyonlar.DurumDegistir(ilk.Id, RezervasyonDurumu.Onaylandi));
    }

    [Theory]
    [InlineData(30)]   // çok kısa
    [InlineData(240)]  // çok uzun
    [InlineData(75)]   // 30'un katı değil
    public void Gecersiz_Sure_Reddedilir(int sureDakika)
    {
        Assert.Throws<DogrulamaException>(() => _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19, sureDakika)));
    }

    [Fact]
    public void Calisma_Saati_Disi_Reddedilir()
    {
        var erken = SabitZaman.Simdi.Date.AddDays(1).AddHours(8);
        var gec = SabitZaman.Simdi.Date.AddDays(1).AddHours(23).AddMinutes(30);

        Assert.Throws<DogrulamaException>(() => _o.Rezervasyonlar.Olustur(_o.Istek(erken)));
        Assert.Throws<DogrulamaException>(() => _o.Rezervasyonlar.Olustur(_o.Istek(gec, 60)));
    }

    [Fact]
    public void Gece_Yarisinda_Biten_Rezervasyon_Gecerlidir()
    {
        var t = SabitZaman.Simdi.Date.AddDays(1).AddHours(23);
        var satir = _o.Rezervasyonlar.Olustur(_o.Istek(t, 60));
        Assert.Equal(SabitZaman.Simdi.Date.AddDays(2), satir.Bitis);
    }

    [Fact]
    public void Gecmis_Saate_Yeni_Rezervasyon_Yapilamaz()
    {
        var gecmis = SabitZaman.Simdi.Date.AddHours(9);
        Assert.Throws<DogrulamaException>(() => _o.Rezervasyonlar.Olustur(_o.Istek(gecmis)));
    }

    [Fact]
    public void Pasif_Saha_Veya_Musteri_Icin_Rezervasyon_Yapilamaz()
    {
        var saha = _o.Sahalar.Getir(_o.AcikSaha.Id);
        saha.Aktif = false;
        _o.Sahalar.Kaydet(saha);

        Assert.Throws<IsKuraliException>(() => _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19)));
    }

    [Fact]
    public void Tasima_Cakisma_Varsa_Reddedilir_Ve_Kayit_Degismez()
    {
        _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        var ikinci = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19.AddHours(2)));

        Assert.Throws<RezervasyonCakismaException>(() =>
            _o.Rezervasyonlar.Tasi(ikinci.Id, _o.AcikSaha.Id, Yarin19, Yarin19.AddHours(1)));

        Assert.Equal(Yarin19.AddHours(2), _o.Rezervasyonlar.DetayGetir(ikinci.Id).Ozet.Baslangic);
    }

    [Fact]
    public void Bos_Saatler_Dolu_Saatleri_Icermez()
    {
        _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19, 120));

        var bos = _o.Rezervasyonlar.BosSaatler(_o.AcikSaha.Id, Yarin19.Date, 60);

        Assert.DoesNotContain(Yarin19, bos);
        Assert.DoesNotContain(Yarin19.AddMinutes(30), bos);
        Assert.DoesNotContain(Yarin19.AddHours(1), bos);
        Assert.Contains(Yarin19.AddHours(-1), bos);
        Assert.Contains(Yarin19.AddHours(2), bos);
    }

    // ---------- Ürün kalemleri ----------

    [Fact]
    public void Urun_Eklenince_Stok_Duser_Ve_Tutar_Artar()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));

        _o.Rezervasyonlar.KalemEkle(r.Id, _o.Su.Id, 4);

        var detay = _o.Rezervasyonlar.DetayGetir(r.Id);
        Assert.Equal(40m, detay.Ozet.UrunTutari);
        Assert.Equal(1000m, detay.Ozet.ToplamTutar);
        Assert.Equal(6, _o.Urunler.Getir(_o.Su.Id).Stok);
    }

    [Fact]
    public void Yetersiz_Stok_Hata_Verir()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        Assert.Throws<StokYetersizException>(() => _o.Rezervasyonlar.KalemEkle(r.Id, _o.Su.Id, 11));
        Assert.Equal(10, _o.Urunler.Getir(_o.Su.Id).Stok);
    }

    [Fact]
    public void Kalem_Silinince_Stok_Iade_Edilir()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        _o.Rezervasyonlar.KalemEkle(r.Id, _o.Su.Id, 3);
        var kalem = _o.Rezervasyonlar.DetayGetir(r.Id).Kalemler.Single();

        _o.Rezervasyonlar.KalemSil(kalem.Id);

        Assert.Equal(10, _o.Urunler.Getir(_o.Su.Id).Stok);
    }

    [Fact]
    public void Rezervasyon_Iptalinde_Kalemler_Iade_Edilir()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        _o.Rezervasyonlar.KalemEkle(r.Id, _o.Su.Id, 5);

        _o.Rezervasyonlar.DurumDegistir(r.Id, RezervasyonDurumu.Iptal);

        Assert.Equal(10, _o.Urunler.Getir(_o.Su.Id).Stok);
        Assert.Empty(_o.Rezervasyonlar.DetayGetir(r.Id).Kalemler);
    }

    // ---------- Ödemeler ----------

    [Fact]
    public void Odeme_Kalan_Tutari_Azaltir()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));

        _o.Rezervasyonlar.OdemeEkle(r.Id, 300m, OdemeYontemi.Nakit);

        var ozet = _o.Rezervasyonlar.DetayGetir(r.Id).Ozet;
        Assert.Equal(300m, ozet.OdenenTutar);
        Assert.Equal(660m, ozet.KalanTutar);
    }

    [Fact]
    public void Odeme_Kalan_Borctan_Fazla_Olamaz()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        Assert.Throws<IsKuraliException>(() => _o.Rezervasyonlar.OdemeEkle(r.Id, 961m, OdemeYontemi.Kart));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Odeme_Tutari_Pozitif_Olmali(int tutar)
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        Assert.Throws<DogrulamaException>(() => _o.Rezervasyonlar.OdemeEkle(r.Id, tutar, OdemeYontemi.Nakit));
    }

    [Fact]
    public void Odemesi_Alinmis_Rezervasyon_Iptal_Edilemez_Ve_Silinemez()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        _o.Rezervasyonlar.OdemeEkle(r.Id, 100m, OdemeYontemi.Nakit);

        Assert.Throws<IsKuraliException>(() => _o.Rezervasyonlar.DurumDegistir(r.Id, RezervasyonDurumu.Iptal));
        Assert.Throws<IsKuraliException>(() => _o.Rezervasyonlar.Sil(r.Id));
    }

    [Fact]
    public void Odeme_Silinince_Iptal_Edilebilir()
    {
        var r = _o.Rezervasyonlar.Olustur(_o.Istek(Yarin19));
        _o.Rezervasyonlar.OdemeEkle(r.Id, 100m, OdemeYontemi.Nakit);
        var odeme = _o.Rezervasyonlar.DetayGetir(r.Id).Odemeler.Single();

        _o.Rezervasyonlar.OdemeSil(odeme.Id);
        _o.Rezervasyonlar.DurumDegistir(r.Id, RezervasyonDurumu.Iptal);

        Assert.Equal(RezervasyonDurumu.Iptal, _o.Rezervasyonlar.DetayGetir(r.Id).Ozet.Durum);
    }
}
