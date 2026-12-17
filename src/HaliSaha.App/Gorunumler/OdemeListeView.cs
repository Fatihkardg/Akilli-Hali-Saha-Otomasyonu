using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Formlar;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Gorunumler;

/// <summary>Alınan ödemelerin tarih aralığına göre listesi ve toplamı.</summary>
public sealed class OdemeListeView : XtraUserControl, IGorunum
{
    private readonly Hizmetler _h;
    private readonly GridControl _grid = GridYardimcisi.OlusturGrid();
    private readonly DateEdit _bas = new();
    private readonly DateEdit _bit = new();
    private readonly AracCubugu _arac = new();
    private readonly LabelControl _toplam = new() { AllowHtmlString = true, Margin = new Padding(16, 10, 0, 0) };
    private bool _hazir;

    public string Baslik => "Ödemeler";

    public OdemeListeView(Hizmetler h)
    {
        _h = h;
        Dock = DockStyle.Fill;
        Controls.Add(_grid);
        Controls.Add(_arac);

        _arac.Etiket("Tarih aralığı:");
        _arac.Kutu(_bas, 140);
        _arac.Etiket("–");
        _arac.Kutu(_bit, 140);
        _arac.Controls.Add(_toplam);
        _arac.SatirSonu();

        _bas.DateTime = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _bit.DateTime = DateTime.Today;

        _arac.Dugme("Rezervasyonu aç", "outlook inspired/payment", RezervasyonuAc);
        _arac.Dugme("Ödemeyi sil", "outlook inspired/delete", Sil);
        _arac.Dugme("Yenile", "icon builder/actions_refresh", Yenile);
        _arac.Dugme("Excel", "export/exporttoxlsx", () => GridYardimcisi.ExcelAktar(_grid, "Odemeler", FindForm()));
        _arac.Dugme("PDF", "export/exporttopdf", () => GridYardimcisi.PdfAktar(_grid, "Odemeler", FindForm()));
        _arac.Dugme("Yazdır", "outlook inspired/print", () => GridYardimcisi.Onizleme(_grid));

        var v = _grid.Gorunum();
        v.Kolon("Tarih", "Ödeme zamanı", 130, "dd.MM.yyyy HH:mm").SortOrder = DevExpress.Data.ColumnSortOrder.Descending;
        v.Kolon("MusteriAdSoyad", "Müşteri", 160);
        v.Kolon("SahaAdi", "Saha", 120);
        v.Kolon("RezervasyonBaslangic", "Rezervasyon", 130, "dd.MM.yyyy HH:mm");
        v.ParaKolonu("Tutar", "Tutar", 110, toplam: true);
        v.Kolon("YontemMetni", "Yöntem", 90);
        v.Kolon("Aciklama", "Açıklama", 180);
        v.DoubleClick += (_, _) =>
        {
            if (v.CalcHitInfo(_grid.PointToClient(MousePosition)).InRow) RezervasyonuAc();
        };

        _bas.EditValueChanged += (_, _) => { if (_hazir) Yenile(); };
        _bit.EditValueChanged += (_, _) => { if (_hazir) Yenile(); };
    }

    private OdemeSatiri? Secili => _grid.Gorunum().GetFocusedRow() as OdemeSatiri;

    public void Yenile()
    {
        _hazir = true;
        UiYardimcilari.Calistir(this, () =>
        {
            var liste = _h.Rezervasyonlar.OdemeListele(_bas.DateTime.Date, _bit.DateTime.Date.AddDays(1)).ToList();
            _grid.DataSource = liste;
            _toplam.Text = $"{liste.Count} ödeme  •  toplam <b>{liste.Sum(o => o.Tutar):N2} ₺</b>";
        });
    }

    private void RezervasyonuAc()
    {
        if (Secili is not { } o) { UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir ödeme seçin."); return; }
        using var form = new RezervasyonForm(_h, o.RezervasyonId);
        form.ShowDialog(FindForm());
        if (form.Degisti) Yenile();
    }

    private void Sil()
    {
        if (Secili is not { } o) { UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir ödeme seçin."); return; }
        if (!UiYardimcilari.Onay(this, $"{o.MusteriAdSoyad} için {o.Tutar:N2} ₺ tutarındaki ödeme kaydı silinsin mi?", "Silme onayı"))
            return;
        if (UiYardimcilari.Calistir(this, () => _h.Rezervasyonlar.OdemeSil(o.Id))) Yenile();
    }
}
