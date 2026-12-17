using DevExpress.Utils;
using DevExpress.XtraCharts;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Gorunumler;

/// <summary>DevExpress ChartControl ile gelir ve doluluk grafikleri.</summary>
public static class GrafikYardimcisi
{
    public static readonly Color Yesil = Color.FromArgb(46, 160, 100);
    public static readonly Color Mavi = Color.FromArgb(52, 120, 220);

    public static ChartControl YeniGrafik()
    {
        var c = new ChartControl { Dock = DockStyle.Fill };
        c.Legend.Visibility = DefaultBoolean.False;
        c.ToolTipEnabled = DefaultBoolean.True;
        c.BorderOptions.Visibility = DefaultBoolean.False;
        return c;
    }

    public static void GelirDoldur(ChartControl c, IReadOnlyList<GunlukGelir> veri)
    {
        c.Series.Clear();
        var seri = new Series("Tahsilat", ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var g in veri) seri.Points.Add(new SeriesPoint(g.TarihMetni, (double)g.Tutar));
        seri.LabelsVisibility = DefaultBoolean.False;
        seri.ToolTipPointPattern = "{A}: {V:#,##0} ₺";
        c.Series.Add(seri);
        seri.View.Color = Yesil;

        if (c.Diagram is XYDiagram d)
        {
            d.AxisY.Label.TextPattern = "{V:#,##0} ₺";
            d.AxisY.GridLines.Visible = true;
            d.AxisY.WholeRange.AlwaysShowZeroLevel = true;
            d.AxisX.Label.Staggered = false;
            d.AxisX.Label.ResolveOverlappingOptions.AllowRotate = true;
            d.AxisX.Label.ResolveOverlappingOptions.AllowHide = true;
        }
    }

    public static void DolulukDoldur(ChartControl c, IReadOnlyList<SahaDolulukSatiri> veri)
    {
        c.Series.Clear();
        var seri = new Series("Doluluk", ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var s in veri) seri.Points.Add(new SeriesPoint(s.SahaAdi, s.DolulukYuzdesi));
        seri.LabelsVisibility = DefaultBoolean.True;
        seri.Label.TextPattern = "%{V:N1}";
        seri.ToolTipPointPattern = "{A}: %{V:N1}";
        c.Series.Add(seri);
        seri.View.Color = Mavi;

        if (c.Diagram is XYDiagram d)
        {
            d.AxisY.WholeRange.SetMinMaxValues(0, 100);
            d.AxisY.Label.TextPattern = "%{V}";
            d.AxisY.GridLines.Visible = true;
        }
    }
}
