using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using HaliSaha.Core.Entities;
using HaliSaha.Core.Services;

namespace HaliSaha.App.Formlar;

public sealed class SahaForm : KayitFormTemeli
{
    private readonly SahaServisi _servis;
    private readonly Saha? _mevcut;

    private readonly TextEdit _ad = new();
    private readonly ImageComboBoxEdit _tur = new();
    private readonly SpinEdit _kapasite = SecenekYardimcisi.TamSayiKutusu(7, 4, 11);
    private readonly SpinEdit _ucret = SecenekYardimcisi.ParaKutusu(800);
    private readonly MemoEdit _aciklama = new();
    private readonly CheckEdit _aktif = new() { Text = "Kullanımda (rezervasyona açık)", Checked = true };

    public SahaForm(SahaServisi servis, Saha? mevcut = null)
        : base(mevcut is null ? "Yeni Saha" : "Saha Düzenle", new Size(500, 400))
    {
        _servis = servis;
        _mevcut = mevcut;

        _ad.Properties.MaxLength = 60;
        _tur.Properties.Items.Add(new ImageComboBoxItem("Açık saha", typeof(AcikSaha), -1));
        _tur.Properties.Items.Add(new ImageComboBoxItem("Kapalı saha (%20 ek ücret)", typeof(KapaliSaha), -1));
        _tur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _tur.EditValue = mevcut?.GetType() ?? typeof(AcikSaha);
        _tur.Enabled = mevcut is null; // Kayıtlı sahanın türü sonradan değiştirilemez.
        _kapasite.Properties.Increment = 1;
        _aciklama.Height = 60;
        _kapasite.ToolTip = "Takım başına oyuncu sayısı (7 = 7x7)";

        Alan("Saha adı", _ad);
        Alan("Saha türü", _tur);
        Alan("Kapasite", _kapasite);
        Alan("Saatlik ücret", _ucret);
        Alan("Açıklama", _aciklama);
        Alan("", _aktif);

        Zorunlu(_ad, "Saha adı boş bırakılamaz.");
        Kural(_ucret, v => Convert.ToDecimal(v ?? 0) > 0 ? null : "Saatlik ücret sıfırdan büyük olmalıdır.");

        if (mevcut is not null)
        {
            _ad.Text = mevcut.Ad;
            _kapasite.Value = mevcut.Kapasite;
            _ucret.Value = mevcut.SaatlikUcret;
            _aciklama.Text = mevcut.Aciklama;
            _aktif.Checked = mevcut.Aktif;
        }
    }

    protected override void Kaydet()
    {
        Saha saha = _mevcut ?? ((Type)_tur.EditValue == typeof(KapaliSaha) ? new KapaliSaha() : new AcikSaha());
        saha.Ad = _ad.Text;
        saha.Kapasite = (int)_kapasite.Value;
        saha.SaatlikUcret = _ucret.Value;
        saha.Aciklama = string.IsNullOrWhiteSpace(_aciklama.Text) ? null : _aciklama.Text.Trim();
        saha.Aktif = _aktif.Checked;
        _servis.Kaydet(saha);
    }
}
