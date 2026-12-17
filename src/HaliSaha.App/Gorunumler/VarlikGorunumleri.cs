using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Formlar;
using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Services;

namespace HaliSaha.App.Gorunumler;

public sealed class MusteriListeView : KayitListesiView<Musteri>
{
    private readonly Hizmetler _h;

    public MusteriListeView(Hizmetler h) : base("Müşteriler")
    {
        _h = h;
    }

    protected override VarlikServisi<Musteri> Servis => _h.Musteriler;
    protected override string Etiket(Musteri m) => m.AdSoyad;
    protected override bool PasifMi(Musteri m) => !m.Aktif;

    protected override void KolonlariOlustur(GridView t)
    {
        var ad = t.Kolon("AdSoyad", "Ad Soyad", 200);
        ad.SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;
        t.Kolon("TelefonGosterim", "Telefon", 130);
        t.Kolon("Eposta", "E-posta", 200);
        var tip = t.Kolon("Tip", "Müşteri tipi", 100);
        tip.ColumnEdit = SecenekYardimcisi.EnumDeposu<MusteriTipi>();
        Grid.RepositoryItems.Add(tip.ColumnEdit);
        t.Kolon("Aktif", "Aktif", 60);
        t.Kolon("OlusturmaTarihi", "Kayıt tarihi", 110, "dd.MM.yyyy");
        t.Kolon("Notlar", "Notlar", 220);
    }

    protected override bool FormuGoster(Musteri? mevcut)
    {
        using var form = new MusteriForm(_h.Musteriler, mevcut);
        return form.ShowDialog(FindForm()) == DialogResult.OK;
    }
}

public sealed class SahaListeView : KayitListesiView<Saha>
{
    private readonly Hizmetler _h;

    public SahaListeView(Hizmetler h) : base("Sahalar")
    {
        _h = h;
    }

    protected override VarlikServisi<Saha> Servis => _h.Sahalar;
    protected override string Etiket(Saha s) => s.Ad;
    protected override bool PasifMi(Saha s) => !s.Aktif;

    protected override void KolonlariOlustur(GridView t)
    {
        t.Kolon("Ad", "Saha adı", 180).SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;
        t.Kolon("Tur", "Tür", 80);
        t.Kolon("KapasiteMetni", "Kapasite", 80);
        t.ParaKolonu("SaatlikUcret", "Temel saatlik ücret", 140);
        t.Kolon("Aktif", "Kullanımda", 80);
        t.Kolon("Aciklama", "Açıklama", 300);
    }

    protected override bool FormuGoster(Saha? mevcut)
    {
        using var form = new SahaForm(_h.Sahalar, mevcut);
        return form.ShowDialog(FindForm()) == DialogResult.OK;
    }
}

public sealed class UrunListeView : KayitListesiView<Urun>
{
    private readonly Hizmetler _h;

    public UrunListeView(Hizmetler h) : base("Kantin / Ekipman")
    {
        _h = h;
        Dugme("Stok girişi", "icon builder/shopping_box", StokGirisi);
    }

    protected override VarlikServisi<Urun> Servis => _h.Urunler;
    protected override string Etiket(Urun u) => u.Ad;
    protected override bool PasifMi(Urun u) => !u.Aktif;

    protected override void KolonlariOlustur(GridView t)
    {
        t.Kolon("Ad", "Ürün", 200).SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;
        var kat = t.Kolon("Kategori", "Kategori", 100);
        kat.ColumnEdit = SecenekYardimcisi.EnumDeposu<UrunKategorisi>();
        Grid.RepositoryItems.Add(kat.ColumnEdit);
        t.ParaKolonu("Fiyat", "Birim fiyat", 110);
        t.Kolon("Stok", "Stok", 70, hiza: DevExpress.Utils.HorzAlignment.Far);
        t.Kolon("Aktif", "Satışta", 70);

        // Kritik stok kırmızı ve kalın görünür.
        t.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == "Stok" && t.GetRow(e.RowHandle) is Urun u && u.StokKritik)
            {
                e.Appearance.ForeColor = Color.Firebrick;
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
        };
    }

    protected override bool FormuGoster(Urun? mevcut)
    {
        using var form = new UrunForm(_h.Urunler, mevcut);
        return form.ShowDialog(FindForm()) == DialogResult.OK;
    }

    private void StokGirisi()
    {
        if (Secili is not { } urun)
        {
            UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir ürün seçin.");
            return;
        }

        var girdi = XtraInputBox.Show($"'{urun.Ad}' için eklenecek adet (mevcut stok: {urun.Stok}):", "Stok girişi", "10");
        if (string.IsNullOrWhiteSpace(girdi)) return;
        if (!int.TryParse(girdi, out var adet) || adet <= 0)
        {
            UiYardimcilari.Bilgi(this, "Lütfen sıfırdan büyük bir tam sayı girin.", "Geçersiz adet");
            return;
        }
        if (UiYardimcilari.Calistir(this, () => _h.Urunler.StokEkle(urun.Id, adet))) Yenile();
    }
}
