using HaliSaha.Core.Interfaces;
using HaliSaha.Core.Services;

namespace HaliSaha.App.Altyapi;

/// <summary>Arayüzün ihtiyaç duyduğu servisleri tek pakette toplar (bağımlılık enjeksiyonu ile oluşturulur).</summary>
public sealed class Hizmetler
{
    public Hizmetler(
        MusteriServisi musteriler,
        SahaServisi sahalar,
        UrunServisi urunler,
        RezervasyonServisi rezervasyonlar,
        RaporServisi raporlar,
        AiBaglamOlusturucu aiBaglam,
        IAiAsistan ai,
        UygulamaAyarlari ayarlar)
    {
        Musteriler = musteriler;
        Sahalar = sahalar;
        Urunler = urunler;
        Rezervasyonlar = rezervasyonlar;
        Raporlar = raporlar;
        AiBaglam = aiBaglam;
        Ai = ai;
        Ayarlar = ayarlar;
    }

    public MusteriServisi Musteriler { get; }
    public SahaServisi Sahalar { get; }
    public UrunServisi Urunler { get; }
    public RezervasyonServisi Rezervasyonlar { get; }
    public RaporServisi Raporlar { get; }
    public AiBaglamOlusturucu AiBaglam { get; }
    public IAiAsistan Ai { get; }
    public UygulamaAyarlari Ayarlar { get; }
}
