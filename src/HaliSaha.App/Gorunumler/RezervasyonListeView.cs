using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Formlar;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Gorunumler;

/// <summary>Tarih aralığına göre rezervasyon listesi; durum değiştirme, silme ve dışa aktarma işlemleri.</summary>
public sealed class RezervasyonListeView : XtraUserControl, IGorunum
{
    private readonly Hizmetler _h;
    private readonly GridControl _grid = GridYardimcisi.OlusturGrid();
    private readonly DateEdit _bas = new();
    private readonly DateEdit _bit = new();
    private readonly ImageComboBoxEdit _durumFiltresi = new();
    private readonly AracCubugu _arac = new();
    private readonly LabelControl _sayac = new();
    private List<RezervasyonSatiri> _tum = new();
    private bool _hazir;

    public string Baslik => "Rezervasyonlar";

    public RezervasyonListeView(Hizmetler h)
    {
        _h = h;
        Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(_arac);

        // Üst satır: filtreler
        _arac.Etiket("Tarih aralığı:");
        _arac.Kutu(_bas, 140);
        _arac.Etiket("–");
        _arac.Kutu(_bit, 140);
        _arac.Etiket("Durum:");
        _durumFiltresi.Properties.Items.Add(new ImageComboBoxItem("Tümü", null, -1));
        _durumFiltresi.Properties.Items.AddRange(SecenekYardimcisi.Ogeler<RezervasyonDurumu>());
        _durumFiltresi.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _durumFiltresi.EditValue = null;
        _arac.Kutu(_durumFiltresi, 130);
        _sayac.Appearance.ForeColor = Color.Gray;
        _sayac.Margin = new Padding(16, 10, 0, 0);
        _arac.Controls.Add(_sayac);
        _arac.SatirSonu();

        _bas.DateTime = DateTime.Today;
        _bit.DateTime = DateTime.Today.AddDays(14);

        // Alt satır: işlem düğmeleri
        _arac.Dugme("Yeni", "outlook inspired/new", Yeni);
        _arac.Dugme("Düzenle", "icon builder/actions_edit", Duzenle);
        _arac.Dugme("Onayla", "icon builder/actions_checkcircled", () => DurumDegistir(RezervasyonDurumu.Onaylandi));
        _arac.Dugme("Tamamlandı", "outlook inspired/completed", () => DurumDegistir(RezervasyonDurumu.Tamamlandi));
        _arac.Dugme("İptal et", "icon builder/actions_removecircled", () => DurumDegistir(RezervasyonDurumu.Iptal));
        _arac.Dugme("Sil", "outlook inspired/delete", Sil);
        _arac.Dugme("Excel", "export/exporttoxlsx", () => GridYardimcisi.ExcelAktar(_grid, "Rezervasyonlar", FindForm()));
        _arac.Dugme("Yazdır", "outlook inspired/print", () => GridYardimcisi.Onizleme(_grid));

        var v = _grid.Gorunum();
        RezervasyonKolonlari.Ekle(v);
        GridYardimcisi.DurumRenkleriniUygula(v);
        v.DoubleClick += (_, _) =>
        {
            if (v.CalcHitInfo(_grid.PointToClient(MousePosition)).InRow) Duzenle();
        };

        _bas.EditValueChanged += (_, _) => { if (_hazir) Yenile(); };
        _bit.EditValueChanged += (_, _) => { if (_hazir) Yenile(); };
        _durumFiltresi.EditValueChanged += (_, _) => { if (_hazir) FiltreUygula(); };
    }

    private RezervasyonSatiri? Secili => _grid.Gorunum().GetFocusedRow() as RezervasyonSatiri;

    public void Yenile()
    {
        _hazir = true;
        var seciliId = Secili?.Id;
        UiYardimcilari.Calistir(this, () =>
        {
            var bas = _bas.DateTime.Date;
            var bit = _bit.DateTime.Date.AddDays(1);
            _tum = _h.Rezervasyonlar.Listele(bas, bit).ToList();
        });
        FiltreUygula();
        if (seciliId is int id) _grid.Gorunum().Odaklan<RezervasyonSatiri>(r => r.Id == id);
    }

    private void FiltreUygula()
    {
        var liste = _durumFiltresi.EditValue is RezervasyonDurumu d ? _tum.Where(r => r.Durum == d).ToList() : _tum;
        _grid.DataSource = liste;
        var toplam = liste.Where(r => r.Durum != RezervasyonDurumu.Iptal).Sum(r => r.ToplamTutar);
        _sayac.Text = $"{liste.Count} rezervasyon  •  iptal hariç toplam {toplam:N0} ₺";
    }

    private void Yeni()
    {
        using var form = new RezervasyonForm(_h);
        form.ShowDialog(FindForm());
        if (form.Degisti) Yenile();
    }

    private void Duzenle()
    {
        if (Secili is not { } r) { UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir rezervasyon seçin."); return; }
        using var form = new RezervasyonForm(_h, r.Id);
        form.ShowDialog(FindForm());
        if (form.Degisti) Yenile();
    }

    private void DurumDegistir(RezervasyonDurumu yeni)
    {
        if (Secili is not { } r) { UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir rezervasyon seçin."); return; }
        if (yeni == RezervasyonDurumu.Iptal &&
            !UiYardimcilari.Onay(this, $"{r.MusteriAdSoyad} adına {r.Baslangic:dd.MM HH:mm} rezervasyonu iptal edilsin mi?"))
            return;
        if (UiYardimcilari.Calistir(this, () => _h.Rezervasyonlar.DurumDegistir(r.Id, yeni))) Yenile();
    }

    private void Sil()
    {
        if (Secili is not { } r) { UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir rezervasyon seçin."); return; }
        if (!UiYardimcilari.Onay(this,
                $"{r.MusteriAdSoyad} adına {r.Baslangic:dd.MM.yyyy HH:mm} rezervasyonu kalıcı olarak silinsin mi?\n(İptal etmek için 'İptal et' düğmesini kullanın.)",
                "Silme onayı")) return;
        if (UiYardimcilari.Calistir(this, () => _h.Rezervasyonlar.Sil(r.Id))) Yenile();
    }
}
