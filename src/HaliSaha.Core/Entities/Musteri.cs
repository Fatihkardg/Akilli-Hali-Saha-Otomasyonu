using HaliSaha.Core.Enums;
using HaliSaha.Core.Exceptions;
using HaliSaha.Core.Helpers;

namespace HaliSaha.Core.Entities;

public class Musteri : BaseEntity
{
    private string _ad = "";
    private string _soyad = "";
    private string _telefon = "";
    private string? _eposta;

    /// <summary>Kapsülleme: değerler property üzerinden doğrulanarak atanır.</summary>
    public string Ad
    {
        get => _ad;
        set => _ad = Dogrulayici.ZorunluMetin(value, "Ad", 40);
    }

    public string Soyad
    {
        get => _soyad;
        set => _soyad = Dogrulayici.ZorunluMetin(value, "Soyad", 40);
    }

    public string Telefon
    {
        get => _telefon;
        set => _telefon = TelefonYardimcisi.Normallestir(value);
    }

    public string? Eposta
    {
        get => _eposta;
        set
        {
            if (string.IsNullOrWhiteSpace(value)) { _eposta = null; return; }
            if (!Dogrulayici.EpostaGecerliMi(value))
                throw new DogrulamaException("E-posta adresi geçerli bir biçimde değil.");
            _eposta = value.Trim();
        }
    }

    public MusteriTipi Tip { get; set; } = MusteriTipi.Normal;
    public string? Notlar { get; set; }
    public bool Aktif { get; set; } = true;

    public ICollection<Rezervasyon> Rezervasyonlar { get; set; } = new List<Rezervasyon>();

    public string AdSoyad => $"{Ad} {Soyad}";
    public string TelefonGosterim => TelefonYardimcisi.Bicimle(Telefon);
}
