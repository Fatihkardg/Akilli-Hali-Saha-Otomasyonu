using DevExpress.XtraEditors;
using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Services;

namespace HaliSaha.App.Formlar;

public sealed class UrunForm : KayitFormTemeli
{
    private readonly UrunServisi _servis;
    private readonly Urun _urun;

    private readonly TextEdit _ad = new();
    private readonly ImageComboBoxEdit _kategori;
    private readonly SpinEdit _fiyat = SecenekYardimcisi.ParaKutusu(0, 10000);
    private readonly SpinEdit _stok = SecenekYardimcisi.TamSayiKutusu(0, 0, 100000);
    private readonly CheckEdit _aktif = new() { Text = "Satışta", Checked = true };

    public UrunForm(UrunServisi servis, Urun? mevcut = null)
        : base(mevcut is null ? "Yeni Ürün" : "Ürün Düzenle", new Size(460, 300))
    {
        _servis = servis;
        _urun = mevcut ?? new Urun();
        _kategori = SecenekYardimcisi.EnumKutusu(_urun.Kategori);
        _ad.Properties.MaxLength = 60;
        _fiyat.Properties.Increment = 5;

        Alan("Ürün adı", _ad);
        Alan("Kategori", _kategori);
        Alan("Birim fiyat", _fiyat);
        Alan("Stok adedi", _stok);
        Alan("", _aktif);

        Zorunlu(_ad, "Ürün adı boş bırakılamaz.");

        if (mevcut is not null)
        {
            _ad.Text = mevcut.Ad;
            _fiyat.Value = mevcut.Fiyat;
            _stok.Value = mevcut.Stok;
            _aktif.Checked = mevcut.Aktif;
        }
    }

    protected override void Kaydet()
    {
        _urun.Ad = _ad.Text;
        _urun.Kategori = SecenekYardimcisi.Oku<UrunKategorisi>(_kategori);
        _urun.Fiyat = _fiyat.Value;
        _urun.Stok = (int)_stok.Value;
        _urun.Aktif = _aktif.Checked;
        _servis.Kaydet(_urun);
    }
}
