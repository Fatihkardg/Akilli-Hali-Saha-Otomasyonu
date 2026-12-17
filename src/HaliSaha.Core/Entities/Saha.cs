using HaliSaha.Core.Exceptions;
using HaliSaha.Core.Helpers;

namespace HaliSaha.Core.Entities;

/// <summary>
/// Soyut saha sınıfı. Açık ve kapalı sahalar bu sınıftan türer; fiyat çarpanı ve tür bilgisi
/// türetilmiş sınıflarda farklı davranır (çok biçimlilik).
/// </summary>
public abstract class Saha : BaseEntity
{
    private string _ad = "";
    private int _kapasite = 7;
    private decimal _saatlikUcret = 1000m;

    public string Ad
    {
        get => _ad;
        set => _ad = Dogrulayici.ZorunluMetin(value, "Saha adı", 60);
    }

    /// <summary>Takım başına oyuncu sayısı (5, 6, 7, 8 ...).</summary>
    public int Kapasite
    {
        get => _kapasite;
        set => _kapasite = value is >= 4 and <= 11
            ? value
            : throw new DogrulamaException("Kapasite 4 ile 11 arasında olmalıdır.");
    }

    public decimal SaatlikUcret
    {
        get => _saatlikUcret;
        set => _saatlikUcret = value > 0
            ? value
            : throw new DogrulamaException("Saatlik ücret sıfırdan büyük olmalıdır.");
    }

    public string? Aciklama { get; set; }
    public bool Aktif { get; set; } = true;

    public ICollection<Rezervasyon> Rezervasyonlar { get; set; } = new List<Rezervasyon>();

    /// <summary>Sahanın türü (Açık / Kapalı). Türetilmiş sınıflar belirler.</summary>
    public abstract string Tur { get; }

    /// <summary>Saha türüne bağlı ek ücret çarpanı (ısıtma, aydınlatma vb.).</summary>
    public virtual decimal TurCarpani => 1m;

    public string KapasiteMetni => $"{Kapasite}x{Kapasite}";
}

public class AcikSaha : Saha
{
    public override string Tur => "Açık";
}

public class KapaliSaha : Saha
{
    public override string Tur => "Kapalı";

    /// <summary>Kapalı sahalarda aydınlatma ve ısıtma nedeniyle %20 ek ücret uygulanır.</summary>
    public override decimal TurCarpani => 1.20m;
}
