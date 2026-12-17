using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraReports.UI;
using DevExpress.XtraTab;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Raporlar;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Gorunumler;

/// <summary>Tarih aralığına göre gelir, saha doluluğu, müşteri ve rezervasyon raporları; Excel/PDF/yazdırma desteği.</summary>
public sealed class RaporView : XtraUserControl, IGorunum
{
    private readonly Hizmetler _h;
    private readonly DateEdit _bas = new();
    private readonly DateEdit _bit = new();
    private readonly XtraTabControl _sekmeler = new() { Dock = DockStyle.Fill };

    private readonly ChartControl _gelirGrafik = GrafikYardimcisi.YeniGrafik();
    private readonly GridControl _gelirGrid = GridYardimcisi.OlusturGrid(aramaPaneli: false);
    private readonly LabelControl _gelirOzet = new() { Dock = DockStyle.Top, Height = 30, AllowHtmlString = true, Padding = new Padding(8, 6, 0, 0) };
    private readonly ChartControl _dolulukGrafik = GrafikYardimcisi.YeniGrafik();
    private readonly GridControl _dolulukGrid = GridYardimcisi.OlusturGrid(aramaPaneli: false);
    private readonly GridControl _musteriGrid = GridYardimcisi.OlusturGrid();
    private readonly GridControl _rezervasyonGrid = GridYardimcisi.OlusturGrid();
    private IReadOnlyList<RezervasyonSatiri> _rezervasyonlar = Array.Empty<RezervasyonSatiri>();
    private bool _hazir;

    public string Baslik => "Raporlar";

    public RaporView(Hizmetler h)
    {
        _h = h;
        Dock = DockStyle.Fill;

        // ---- Araç çubuğu ----
        var arac = new AracCubugu();
        arac.Etiket("Rapor dönemi:");
        arac.Kutu(_bas, 140);
        arac.Etiket("–");
        arac.Kutu(_bit, 140);
        HizliAralik(arac, "Son 7 gün", 6);
        HizliAralik(arac, "Son 30 gün", 29);
        HizliAralik(arac, "Son 90 gün", 89);
        arac.SatirSonu();

        arac.Dugme("Raporu getir", "icon builder/actions_refresh", Yenile);
        arac.Dugme("Excel", "export/exporttoxlsx", () => GridYardimcisi.ExcelAktar(AktifGrid, AktifSekmeAdi(), FindForm()));
        arac.Dugme("PDF", "export/exporttopdf", () => GridYardimcisi.PdfAktar(AktifGrid, AktifSekmeAdi(), FindForm()));
        arac.Dugme("Tabloyu yazdır", "outlook inspired/print", () => GridYardimcisi.Onizleme(AktifGrid));
        arac.Dugme("XtraReport raporu", "business objects/bo_report", RaporuAc, "Rezervasyon raporunu DevExpress XtraReport ile önizler.");

        // ---- Sekmeler ----
        SekmeEkle("Gelir", GrafikliSayfa(_gelirGrafik, _gelirGrid, _gelirOzet));
        SekmeEkle("Saha doluluğu", GrafikliSayfa(_dolulukGrafik, _dolulukGrid));
        SekmeEkle("En iyi müşteriler", _musteriGrid);
        SekmeEkle("Rezervasyonlar", _rezervasyonGrid);

        Controls.Add(_sekmeler);
        Controls.Add(arac);

        // ---- Tablolar ----
        var g = _gelirGrid.Gorunum();
        g.Kolon("Tarih", "Gün", 160, "dd.MM.yyyy dddd");
        g.ParaKolonu("Tutar", "Tahsilat", 140, toplam: true);

        var d2 = _dolulukGrid.Gorunum();
        d2.Kolon("SahaAdi", "Saha", 180);
        d2.Kolon("RezerveSaat", "Rezerve saat", 110, "N1", DevExpress.Utils.HorzAlignment.Far);
        d2.Kolon("MusaitSaat", "Müsait saat", 110, "N0", DevExpress.Utils.HorzAlignment.Far);
        d2.Kolon("DolulukYuzdesi", "Doluluk %", 100, "N1", DevExpress.Utils.HorzAlignment.Far);

        var m = _musteriGrid.Gorunum();
        m.Kolon("AdSoyad", "Müşteri", 220);
        m.Kolon("RezervasyonSayisi", "Rezervasyon sayısı", 140, hiza: DevExpress.Utils.HorzAlignment.Far);
        m.ParaKolonu("ToplamHarcama", "Toplam harcama", 150, toplam: true).SortOrder = DevExpress.Data.ColumnSortOrder.Descending;

        var r = _rezervasyonGrid.Gorunum();
        RezervasyonKolonlari.Ekle(r);
        GridYardimcisi.DurumRenkleriniUygula(r);

        _bas.DateTime = DateTime.Today.AddDays(-29);
        _bit.DateTime = DateTime.Today;
    }

    private void HizliAralik(AracCubugu arac, string metin, int gun)
    {
        var d = new SimpleButton { Text = metin, Width = 90, Height = 28, Margin = new Padding(0, 4, 6, 6) };
        d.Click += (_, _) =>
        {
            _bit.EditValue = DateTime.Today;
            _bas.EditValue = DateTime.Today.AddDays(-gun);
        };
        arac.Controls.Add(d);
    }

    private void SekmeEkle(string baslik, Control icerik)
    {
        var sayfa = _sekmeler.TabPages.Add(baslik);
        icerik.Dock = DockStyle.Fill;
        sayfa.Controls.Add(icerik);
    }

    private static Control GrafikliSayfa(ChartControl grafik, GridControl grid, LabelControl? ust = null)
    {
        var bolme = new SplitContainerControl { Horizontal = false, FixedPanel = SplitFixedPanel.Panel2, SplitterPosition = 240, Dock = DockStyle.Fill };
        bolme.Panel1.Controls.Add(grafik);
        if (ust != null) bolme.Panel1.Controls.Add(ust);
        bolme.Panel2.Controls.Add(grid);
        return bolme;
    }

    private GridControl AktifGrid => _sekmeler.SelectedTabPageIndex switch
    {
        0 => _gelirGrid,
        1 => _dolulukGrid,
        2 => _musteriGrid,
        _ => _rezervasyonGrid
    };

    private string AktifSekmeAdi() => _sekmeler.SelectedTabPageIndex switch
    {
        0 => "Gelir",
        1 => "SahaDoluluk",
        2 => "EnIyiMusteriler",
        _ => "Rezervasyonlar"
    };

    public void Yenile()
    {
        _hazir = true;
        var bas = _bas.DateTime.Date;
        var bit = _bit.DateTime.Date;
        if (bit < bas)
        {
            UiYardimcilari.Bilgi(this, "Bitiş tarihi başlangıç tarihinden önce olamaz.", "Geçersiz aralık");
            return;
        }

        UiYardimcilari.Calistir(this, () =>
        {
            var gelir = _h.Raporlar.GelirSerisi(bas, bit);
            GrafikYardimcisi.GelirDoldur(_gelirGrafik, gelir);
            _gelirGrid.DataSource = gelir.ToList();
            var toplam = gelir.Sum(g => g.Tutar);
            var ortalama = gelir.Count == 0 ? 0 : toplam / gelir.Count;
            _gelirOzet.Text = $"Dönem tahsilatı: <b>{toplam:N0} ₺</b>   •   günlük ortalama: <b>{ortalama:N0} ₺</b>   •   {gelir.Count} gün";

            var doluluk = _h.Raporlar.SahaDoluluk(bas, bit);
            GrafikYardimcisi.DolulukDoldur(_dolulukGrafik, doluluk);
            _dolulukGrid.DataSource = doluluk.ToList();

            _musteriGrid.DataSource = _h.Raporlar.EnIyiMusteriler(bas, bit, 20).ToList();

            _rezervasyonlar = _h.Rezervasyonlar.Listele(bas, bit.AddDays(1)).Where(r => r.Durum != RezervasyonDurumu.Iptal).ToList();
            _rezervasyonGrid.DataSource = _rezervasyonlar.ToList();
        });
    }

    private void RaporuAc()
    {
        if (!_hazir) Yenile();
        if (_rezervasyonlar.Count == 0)
        {
            UiYardimcilari.Bilgi(this, "Seçilen dönemde yazdırılacak rezervasyon yok.");
            return;
        }
        UiYardimcilari.Calistir(this, () =>
        {
            var rapor = new RezervasyonRaporu(_rezervasyonlar, _bas.DateTime.Date, _bit.DateTime.Date);
            using var araç = new ReportPrintTool(rapor);
            araç.ShowRibbonPreviewDialog();
        });
    }
}
