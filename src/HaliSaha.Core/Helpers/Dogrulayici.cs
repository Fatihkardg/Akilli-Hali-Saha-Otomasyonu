using System.Net.Mail;
using System.Text.RegularExpressions;
using HaliSaha.Core.Exceptions;

namespace HaliSaha.Core.Helpers;

public static class Dogrulayici
{
    public static string ZorunluMetin(string? deger, string alanAdi, int enFazlaUzunluk)
    {
        if (string.IsNullOrWhiteSpace(deger))
            throw new DogrulamaException($"{alanAdi} boş bırakılamaz.");
        var temiz = deger.Trim();
        if (temiz.Length > enFazlaUzunluk)
            throw new DogrulamaException($"{alanAdi} en fazla {enFazlaUzunluk} karakter olabilir.");
        return temiz;
    }

    public static bool EpostaGecerliMi(string? eposta)
    {
        if (string.IsNullOrWhiteSpace(eposta)) return false;
        try
        {
            var adres = new MailAddress(eposta.Trim());
            return adres.Address == eposta.Trim() && adres.Host.Contains('.');
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public static partial class TelefonYardimcisi
{
    /// <summary>
    /// Telefonu "05XXXXXXXXX" biçimine getirir. 5XXXXXXXXX, 05XXXXXXXXX, +905XXXXXXXXX gibi girdileri kabul eder.
    /// </summary>
    public static string Normallestir(string? girdi)
    {
        if (string.IsNullOrWhiteSpace(girdi))
            throw new DogrulamaException("Telefon boş bırakılamaz.");

        var rakamlar = RakamDisi().Replace(girdi, "");
        if (rakamlar.StartsWith("90") && rakamlar.Length == 12) rakamlar = "0" + rakamlar[2..];
        else if (rakamlar.Length == 10 && rakamlar[0] == '5') rakamlar = "0" + rakamlar;

        if (rakamlar.Length != 11 || !rakamlar.StartsWith("05"))
            throw new DogrulamaException("Telefon 05XX XXX XX XX biçiminde (11 haneli, cep telefonu) olmalıdır.");
        return rakamlar;
    }

    public static bool GecerliMi(string? girdi)
    {
        try { Normallestir(girdi); return true; }
        catch (DogrulamaException) { return false; }
    }

    /// <summary>05321234567 → 0532 123 45 67</summary>
    public static string Bicimle(string telefon) =>
        telefon.Length == 11 ? $"{telefon[..4]} {telefon[4..7]} {telefon[7..9]} {telefon[9..]}" : telefon;

    [GeneratedRegex(@"\D")]
    private static partial Regex RakamDisi();
}
