using HaliSaha.Core.Entities;

namespace HaliSaha.Core.Pricing;

public sealed class FiyatSonucu
{
    public decimal TemelUcret { get; init; }
    public decimal Toplam { get; init; }
    public IReadOnlyList<string> UygulananKurallar { get; init; } = Array.Empty<string>();

    public string Ozet =>
        UygulananKurallar.Count == 0
            ? "Standart tarife"
            : string.Join(" • ", UygulananKurallar);
}

public interface IFiyatHesaplayici
{
    FiyatSonucu Hesapla(Saha saha, Musteri musteri, DateTime baslangic, DateTime bitis);
}

/// <summary>
/// Rezervasyon süresini 30 dakikalık dilimlere böler, her dilime tüm fiyat kurallarının çarpanlarını uygular
/// ve toplamı 5 TL'ye yuvarlar.
/// </summary>
public sealed class FiyatHesaplayici : IFiyatHesaplayici
{
    private static readonly TimeSpan Dilim = TimeSpan.FromMinutes(30);
    private readonly IReadOnlyList<IFiyatKurali> _kurallar;

    public FiyatHesaplayici(IEnumerable<IFiyatKurali> kurallar) => _kurallar = kurallar.ToList();

    /// <summary>Varsayılan tarife: tüm kurallar etkin.</summary>
    public static FiyatHesaplayici Varsayilan() => new(new IFiyatKurali[]
    {
        new SahaTuruKurali(),
        new GunduzIndirimiKurali(),
        new YogunSaatKurali(),
        new HaftaSonuKurali(),
        new MusteriIndirimiKurali()
    });

    public FiyatSonucu Hesapla(Saha saha, Musteri musteri, DateTime baslangic, DateTime bitis)
    {
        if (bitis <= baslangic)
            throw new Exceptions.DogrulamaException("Bitiş saati başlangıçtan sonra olmalıdır.");

        var dilimUcreti = saha.SaatlikUcret / 2m;
        decimal toplam = 0m;
        var uygulanan = new List<string>();

        for (var t = baslangic; t < bitis; t += Dilim)
        {
            var carpan = 1m;
            foreach (var kural in _kurallar)
            {
                var c = kural.DilimCarpani(saha, musteri, t);
                if (c != 1m && !uygulanan.Contains(kural.Ad)) uygulanan.Add(kural.Ad);
                carpan *= c;
            }
            toplam += dilimUcreti * carpan;
        }

        var temel = saha.SaatlikUcret * (decimal)(bitis - baslangic).TotalHours;
        var yuvarlanmis = Math.Round(toplam / 5m, MidpointRounding.AwayFromZero) * 5m;

        return new FiyatSonucu
        {
            TemelUcret = temel,
            Toplam = yuvarlanmis,
            UygulananKurallar = uygulanan
        };
    }
}
