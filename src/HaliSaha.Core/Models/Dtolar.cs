using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;

namespace HaliSaha.Core.Models;

/// <summary>Rezervasyon oluşturma/güncelleme isteği.</summary>
public sealed class RezervasyonIstegi
{
    public int SahaId { get; set; }
    public int MusteriId { get; set; }
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public RezervasyonDurumu Durum { get; set; } = RezervasyonDurumu.Onaylandi;
    public string? Notlar { get; set; }
}

/// <summary>Tabloda (grid) ve takvimde gösterim için düzleştirilmiş rezervasyon satırı.</summary>
public sealed class RezervasyonSatiri
{
    public int Id { get; init; }
    public int SahaId { get; init; }
    public string SahaAdi { get; init; } = "";
    public int MusteriId { get; init; }
    public string MusteriAdSoyad { get; init; } = "";
    public string Telefon { get; init; } = "";
    public DateTime Baslangic { get; init; }
    public DateTime Bitis { get; init; }
    public double SureSaat { get; init; }
    public DateTime Gun => Baslangic.Date;
    public string SaatAraligi => $"{Baslangic:HH:mm} - {Bitis:HH:mm}";
    public RezervasyonDurumu Durum { get; init; }
    public string DurumMetni => Durum.Aciklama();
    public decimal SahaUcreti { get; init; }
    public decimal UrunTutari { get; init; }
    public decimal ToplamTutar { get; init; }
    public decimal OdenenTutar { get; init; }
    public decimal KalanTutar { get; init; }
    public string? Notlar { get; init; }

    public static RezervasyonSatiri Olustur(Rezervasyon r) => new()
    {
        Id = r.Id,
        SahaId = r.SahaId,
        SahaAdi = r.Saha?.Ad ?? "",
        MusteriId = r.MusteriId,
        MusteriAdSoyad = r.Musteri?.AdSoyad ?? "",
        Telefon = r.Musteri?.TelefonGosterim ?? "",
        Baslangic = r.Baslangic,
        Bitis = r.Bitis,
        SureSaat = r.SureSaat,
        Durum = r.Durum,
        SahaUcreti = r.SahaUcreti,
        UrunTutari = r.UrunTutari,
        ToplamTutar = r.ToplamTutar,
        OdenenTutar = r.OdenenTutar,
        KalanTutar = r.KalanTutar,
        Notlar = r.Notlar
    };
}

public sealed class KalemSatiri
{
    public int Id { get; init; }
    public int UrunId { get; init; }
    public string UrunAdi { get; init; } = "";
    public int Adet { get; init; }
    public decimal BirimFiyat { get; init; }
    public decimal Tutar { get; init; }
}

public sealed class OdemeSatiri
{
    public int Id { get; init; }
    public int RezervasyonId { get; init; }
    public DateTime Tarih { get; init; }
    public string MusteriAdSoyad { get; init; } = "";
    public string SahaAdi { get; init; } = "";
    public DateTime RezervasyonBaslangic { get; init; }
    public decimal Tutar { get; init; }
    public OdemeYontemi Yontem { get; init; }
    public string YontemMetni => Yontem.Aciklama();
    public string? Aciklama { get; init; }
}

/// <summary>Rezervasyon ayrıntı ekranı için rezervasyon + kalemler + ödemeler.</summary>
public sealed class RezervasyonDetayi
{
    public required RezervasyonSatiri Ozet { get; init; }
    public IReadOnlyList<KalemSatiri> Kalemler { get; init; } = Array.Empty<KalemSatiri>();
    public IReadOnlyList<OdemeSatiri> Odemeler { get; init; } = Array.Empty<OdemeSatiri>();
}

// ---- Raporlama ----

public sealed class GenelOzet
{
    public int BugunRezervasyon { get; init; }
    public int BugunKalanRezervasyon { get; init; }
    public decimal BugunTahsilat { get; init; }
    public decimal AyTahsilat { get; init; }
    public decimal BekleyenAlacak { get; init; }
    public int DusukStokUrun { get; init; }
}

public sealed class GunlukGelir
{
    public DateTime Tarih { get; init; }
    public string TarihMetni => Tarih.ToString("dd.MM");
    public decimal Tutar { get; init; }
}

public sealed class SahaDolulukSatiri
{
    public string SahaAdi { get; init; } = "";
    public double RezerveSaat { get; init; }
    public double MusaitSaat { get; init; }
    public double DolulukYuzdesi => MusaitSaat <= 0 ? 0 : Math.Round(RezerveSaat / MusaitSaat * 100, 1);
}

public sealed class MusteriOzetSatiri
{
    public int MusteriId { get; init; }
    public string AdSoyad { get; init; } = "";
    public int RezervasyonSayisi { get; init; }
    public decimal ToplamHarcama { get; init; }
}
