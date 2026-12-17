using System.Diagnostics;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.App.Altyapi;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Gorunumler;

/// <summary>DevExpress GridControl için ortak kurulum, kolon ve dışa aktarma işlemleri.</summary>
public static class GridYardimcisi
{
    public static GridControl OlusturGrid(bool aramaPaneli = true)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var v = new GridView(grid);
        grid.MainView = v;
        grid.ViewCollection.Add(v);

        v.OptionsBehavior.Editable = false;
        v.OptionsBehavior.AutoPopulateColumns = false;
        v.OptionsView.ShowGroupPanel = false;
        v.OptionsView.EnableAppearanceEvenRow = true;
        v.OptionsView.ColumnAutoWidth = true;
        v.OptionsSelection.EnableAppearanceFocusedCell = false;
        v.OptionsFind.AlwaysVisible = aramaPaneli;
        v.OptionsFind.FindNullPrompt = "Tabloda ara...";
        v.OptionsFind.ShowClearButton = true;
        v.OptionsFind.ShowFindButton = false;
        v.RowHeight = 28;
        v.ColumnPanelRowHeight = 30;
        return grid;
    }

    public static GridView Gorunum(this GridControl grid) => (GridView)grid.MainView;

    public static GridColumn Kolon(this GridView v, string alan, string baslik, int genislik = 100,
        string? bicim = null, HorzAlignment? hiza = null)
    {
        var k = v.Columns.AddVisible(alan, baslik);
        k.Width = genislik;
        if (bicim != null)
        {
            k.DisplayFormat.FormatType = FormatType.Custom;
            k.DisplayFormat.FormatString = bicim;
        }
        if (hiza != null) k.AppearanceCell.TextOptions.HAlignment = hiza.Value;
        return k;
    }

    public static GridColumn ParaKolonu(this GridView v, string alan, string baslik, int genislik = 110, bool toplam = false)
    {
        var k = v.Kolon(alan, baslik, genislik, UiYardimcilari.ParaBicimi, HorzAlignment.Far);
        if (toplam)
        {
            k.SummaryItem.SummaryType = SummaryItemType.Sum;
            k.SummaryItem.DisplayFormat = "{0:#,##0.00} ₺";
            v.OptionsView.ShowFooter = true;
        }
        return k;
    }

    /// <summary>Verilen satırın değerine göre odaklanır (yenilemeden sonra seçimi korumak için).</summary>
    public static void Odaklan<T>(this GridView v, Func<T, bool> eslesme)
    {
        for (var i = 0; i < v.DataRowCount; i++)
        {
            if (v.GetRow(i) is T satir && eslesme(satir))
            {
                v.FocusedRowHandle = i;
                return;
            }
        }
    }

    /// <summary>Rezervasyon durumuna göre satır rengi (açık tonlar; tema ile uyumlu).</summary>
    public static void DurumRenkleriniUygula(GridView v, string durumAlani = "Durum")
    {
        v.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || v.GetRow(e.RowHandle) is not RezervasyonSatiri r) return;
            switch (r.Durum)
            {
                case RezervasyonDurumu.Iptal:
                    e.Appearance.ForeColor = Color.Gray;
                    e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Strikeout);
                    break;
                case RezervasyonDurumu.Beklemede:
                    e.Appearance.BackColor = Color.FromArgb(255, 248, 225);
                    break;
                case RezervasyonDurumu.Tamamlandi:
                    e.Appearance.ForeColor = Color.FromArgb(90, 90, 90);
                    break;
            }
        };
    }

    // ---------------- Dışa aktarma ve yazdırma ----------------

    public static void ExcelAktar(GridControl grid, string dosyaAdi, IWin32Window? sahip = null)
    {
        using var dlg = new XtraSaveFileDialog
        {
            Filter = "Excel çalışma kitabı (*.xlsx)|*.xlsx",
            FileName = $"{dosyaAdi}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx",
            Title = "Excel'e aktar"
        };
        if (dlg.ShowDialog(sahip) != DialogResult.OK) return;
        UiYardimcilari.Calistir(sahip, () =>
        {
            grid.ExportToXlsx(dlg.FileName);
            DosyaAcmayiSor(sahip, dlg.FileName);
        });
    }

    public static void PdfAktar(GridControl grid, string dosyaAdi, IWin32Window? sahip = null)
    {
        using var dlg = new XtraSaveFileDialog
        {
            Filter = "PDF belgesi (*.pdf)|*.pdf",
            FileName = $"{dosyaAdi}_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
            Title = "PDF'e aktar"
        };
        if (dlg.ShowDialog(sahip) != DialogResult.OK) return;
        UiYardimcilari.Calistir(sahip, () =>
        {
            grid.ExportToPdf(dlg.FileName);
            DosyaAcmayiSor(sahip, dlg.FileName);
        });
    }

    public static void Onizleme(GridControl grid) => grid.ShowRibbonPrintPreview();

    public static void DosyaAcmayiSor(IWin32Window? sahip, string yol)
    {
        if (UiYardimcilari.Onay(sahip, "Dosya kaydedildi. Şimdi açılsın mı?\n\n" + yol, "Dışa aktarma tamam"))
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
    }
}

/// <summary>Rezervasyon satırlarını gösteren tablolar için ortak kolon tanımı.</summary>
public static class RezervasyonKolonlari
{
    public static void Ekle(GridView v, bool tarihGoster = true)
    {
        if (tarihGoster)
            v.Kolon("Gun", "Tarih", 120, "dd.MM.yyyy ddd").SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;
        v.Kolon("SaatAraligi", "Saat", 110);
        // Aynı gün içinde başlangıç saatine göre sıralamak için gizli bir kolon kullanılır.
        v.Columns.AddField("Baslangic").SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;
        v.Kolon("SahaAdi", "Saha", 130);
        v.Kolon("MusteriAdSoyad", "Müşteri", 160);
        v.Kolon("Telefon", "Telefon", 110);
        v.Kolon("DurumMetni", "Durum", 90);
        v.ParaKolonu("ToplamTutar", "Toplam", 100, toplam: true);
        v.ParaKolonu("OdenenTutar", "Ödenen", 100, toplam: true);
        v.ParaKolonu("KalanTutar", "Kalan", 100, toplam: true);
    }
}
