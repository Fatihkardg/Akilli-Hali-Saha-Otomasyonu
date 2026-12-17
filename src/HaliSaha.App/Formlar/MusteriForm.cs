using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Mask;
using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Helpers;
using HaliSaha.Core.Services;

namespace HaliSaha.App.Formlar;

public sealed class MusteriForm : KayitFormTemeli
{
    private readonly MusteriServisi _servis;
    private readonly Musteri _musteri;

    private readonly TextEdit _ad = new();
    private readonly TextEdit _soyad = new();
    private readonly TextEdit _telefon = new();
    private readonly TextEdit _eposta = new();
    private readonly ImageComboBoxEdit _tip;
    private readonly MemoEdit _notlar = new();
    private readonly CheckEdit _aktif = new() { Text = "Aktif müşteri" };

    public MusteriForm(MusteriServisi servis, Musteri? mevcut = null)
        : base(mevcut is null ? "Yeni Müşteri" : "Müşteri Düzenle", new Size(480, 400))
    {
        _servis = servis;
        _musteri = mevcut ?? new Musteri();
        _tip = SecenekYardimcisi.EnumKutusu(_musteri.Tip);

        _ad.Properties.MaxLength = 40;
        _soyad.Properties.MaxLength = 40;
        _eposta.Properties.MaxLength = 100;
        _telefon.Properties.Mask.MaskType = MaskType.Simple;
        _telefon.Properties.Mask.EditMask = "0000 000 00 00";
        _telefon.Properties.Mask.SaveLiteral = false;
        _telefon.Properties.Mask.ShowPlaceHolders = false;
        _notlar.Properties.MaxLength = 500;
        _notlar.Height = 60;
        _tip.ToolTip = "Abone %10, takım %15 indirim alır.";
        _telefon.Properties.NullValuePrompt = "05XX XXX XX XX";
        _telefon.Properties.NullValuePromptShowForEmptyValue = true;

        Alan("Ad", _ad);
        Alan("Soyad", _soyad);
        Alan("Telefon", _telefon);
        Alan("E-posta", _eposta);
        Alan("Müşteri tipi", _tip);
        Alan("Notlar", _notlar);
        Alan("", _aktif);

        Zorunlu(_ad, "Ad boş bırakılamaz.");
        Zorunlu(_soyad, "Soyad boş bırakılamaz.");
        Kural(_telefon, v => TelefonYardimcisi.GecerliMi(v?.ToString())
            ? null
            : "Geçerli bir cep telefonu girin (05XX XXX XX XX).");
        Kural(_eposta, v => string.IsNullOrWhiteSpace(v?.ToString()) || Dogrulayici.EpostaGecerliMi(v!.ToString())
            ? null
            : "E-posta adresi geçerli değil.");

        Doldur();
    }

    private void Doldur()
    {
        if (_musteri.Id == 0)
        {
            _aktif.Checked = true;
            return;
        }
        _ad.Text = _musteri.Ad;
        _soyad.Text = _musteri.Soyad;
        _telefon.EditValue = _musteri.Telefon;
        _eposta.Text = _musteri.Eposta;
        _tip.EditValue = _musteri.Tip;
        _notlar.Text = _musteri.Notlar;
        _aktif.Checked = _musteri.Aktif;
    }

    /// <summary>Kaydedilen müşteri (yeni ise Id atanmış olur).</summary>
    public Musteri Sonuc => _musteri;

    protected override void Kaydet()
    {
        _musteri.Ad = _ad.Text;
        _musteri.Soyad = _soyad.Text;
        _musteri.Telefon = _telefon.Text;
        _musteri.Eposta = _eposta.Text;
        _musteri.Tip = SecenekYardimcisi.Oku<MusteriTipi>(_tip);
        _musteri.Notlar = string.IsNullOrWhiteSpace(_notlar.Text) ? null : _notlar.Text.Trim();
        _musteri.Aktif = _aktif.Checked;
        _servis.Kaydet(_musteri);
    }
}
