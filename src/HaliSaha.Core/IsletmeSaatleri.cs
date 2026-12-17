namespace HaliSaha.Core;

/// <summary>Tesisin çalışma saatleri ve rezervasyon süre kuralları.</summary>
public static class IsletmeSaatleri
{
    /// <summary>İlk rezervasyon saati (09:00).</summary>
    public const int AcilisSaati = 9;

    /// <summary>Kapanış saati; 24 = gece yarısı (00:00).</summary>
    public const int KapanisSaati = 24;

    public const int DilimDakika = 30;
    public const int EnKisaSureDakika = 60;
    public const int EnUzunSureDakika = 180;

    public static int GunlukCalismaSaati => KapanisSaati - AcilisSaati;

    public static DateTime Acilis(DateTime gun) => gun.Date.AddHours(AcilisSaati);
    public static DateTime Kapanis(DateTime gun) => gun.Date.AddHours(KapanisSaati);
}
