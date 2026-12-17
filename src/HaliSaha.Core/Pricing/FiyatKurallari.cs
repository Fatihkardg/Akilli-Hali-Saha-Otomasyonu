using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;

namespace HaliSaha.Core.Pricing;

/// <summary>
/// Fiyat kuralı arayüzü (Strateji deseni). Her kural, 30 dakikalık bir dilim için bir çarpan üretir.
/// Yeni bir tarife eklemek için yalnızca bu arayüzü uygulayan yeni bir sınıf yazmak yeterlidir.
/// </summary>
public interface IFiyatKurali
{
    string Ad { get; }

    /// <param name="dilimBaslangic">30 dakikalık dilimin başlangıç zamanı.</param>
    /// <returns>1 = değişiklik yok, 1'den büyük = zam, 1'den küçük = indirim.</returns>
    decimal DilimCarpani(Saha saha, Musteri musteri, DateTime dilimBaslangic);
}

/// <summary>Kapalı sahalar için aydınlatma/ısıtma zammı (saha sınıfının polimorfik özelliğini kullanır).</summary>
public sealed class SahaTuruKurali : IFiyatKurali
{
    public string Ad => "Saha türü ücreti";
    public decimal DilimCarpani(Saha saha, Musteri musteri, DateTime dilim) => saha.TurCarpani;
}

/// <summary>Hafta içi 09:00-17:00 arası %15 gündüz indirimi.</summary>
public sealed class GunduzIndirimiKurali : IFiyatKurali
{
    public string Ad => "Gündüz indirimi (%15)";

    public decimal DilimCarpani(Saha saha, Musteri musteri, DateTime dilim) =>
        HaftaIcimi(dilim) && dilim.Hour is >= 9 and < 17 ? 0.85m : 1m;

    internal static bool HaftaIcimi(DateTime t) => t.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
}

/// <summary>Hafta içi 18:00-23:00 arası yoğun saat zammı (%20).</summary>
public sealed class YogunSaatKurali : IFiyatKurali
{
    public string Ad => "Yoğun saat (%20 zam)";

    public decimal DilimCarpani(Saha saha, Musteri musteri, DateTime dilim) =>
        GunduzIndirimiKurali.HaftaIcimi(dilim) && dilim.Hour is >= 18 and < 23 ? 1.20m : 1m;
}

/// <summary>Cumartesi-Pazar günleri %25 zam.</summary>
public sealed class HaftaSonuKurali : IFiyatKurali
{
    public string Ad => "Hafta sonu (%25 zam)";

    public decimal DilimCarpani(Saha saha, Musteri musteri, DateTime dilim) =>
        GunduzIndirimiKurali.HaftaIcimi(dilim) ? 1m : 1.25m;
}

/// <summary>Abone müşterilere %10, takım müşterilere %15 indirim.</summary>
public sealed class MusteriIndirimiKurali : IFiyatKurali
{
    public string Ad => "Müşteri indirimi";

    public decimal DilimCarpani(Saha saha, Musteri musteri, DateTime dilim) => musteri.Tip switch
    {
        MusteriTipi.Abone => 0.90m,
        MusteriTipi.Takim => 0.85m,
        _ => 1m
    };
}
