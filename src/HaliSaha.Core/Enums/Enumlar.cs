using System.ComponentModel;
using System.Reflection;

namespace HaliSaha.Core.Enums;

public enum MusteriTipi
{
    [Description("Normal")] Normal = 0,
    [Description("Abone")] Abone = 1,
    [Description("Takım")] Takim = 2
}

public enum RezervasyonDurumu
{
    [Description("Beklemede")] Beklemede = 0,
    [Description("Onaylandı")] Onaylandi = 1,
    [Description("Tamamlandı")] Tamamlandi = 2,
    [Description("İptal")] Iptal = 3
}

public enum OdemeYontemi
{
    [Description("Nakit")] Nakit = 0,
    [Description("Kart")] Kart = 1,
    [Description("Havale/EFT")] Havale = 2
}

public enum UrunKategorisi
{
    [Description("İçecek")] Icecek = 0,
    [Description("Yiyecek")] Yiyecek = 1,
    [Description("Ekipman")] Ekipman = 2
}

/// <summary>Enum değerlerini Türkçe etiketleriyle göstermek için yardımcı metotlar.</summary>
public static class EnumEtiket
{
    public static string Aciklama(this Enum deger)
    {
        var alan = deger.GetType().GetField(deger.ToString());
        var ozellik = alan?.GetCustomAttribute<DescriptionAttribute>();
        return ozellik?.Description ?? deger.ToString();
    }

    /// <summary>Bir enum tipindeki tüm değerleri (değer, etiket) çiftleri olarak döndürür.</summary>
    public static IReadOnlyList<EnumSecenegi<T>> Secenekler<T>() where T : struct, Enum =>
        Enum.GetValues<T>().Select(v => new EnumSecenegi<T>(v, v.Aciklama())).ToList();
}

public sealed record EnumSecenegi<T>(T Deger, string Etiket) where T : struct, Enum;
