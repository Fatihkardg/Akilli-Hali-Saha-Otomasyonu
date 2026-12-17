using DevExpress.XtraEditors;

namespace HaliSaha.App.Altyapi;

/// <summary>
/// Düğme, etiket ve filtre kutularını soldan sağa dizen, pencere daralınca alt satıra saran araç çubuğu.
/// Sabit koordinat yerine akışkan düzen kullanır; böylece farklı ekran boyutlarında bozulmaz.
/// </summary>
public sealed class AracCubugu : FlowLayoutPanel
{
    public AracCubugu()
    {
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        WrapContents = true;
        Padding = new Padding(8, 8, 8, 2);
    }

    public SimpleButton Dugme(string metin, string? simge, Action islem, string? ipucu = null)
    {
        var d = new SimpleButton
        {
            Text = metin,
            Height = 36,
            MinimumSize = new Size(86, 36),
            AutoSize = true,
            Margin = new Padding(0, 0, 6, 6),
            ToolTip = ipucu
        };
        if (simge != null)
        {
            d.ImageOptions.SvgImage = UiYardimcilari.Simge(simge);
            d.ImageOptions.SvgImageSize = new Size(18, 18);
        }
        d.Click += (_, _) => islem();
        Controls.Add(d);
        return d;
    }

    public LabelControl Etiket(string metin, bool soluk = false)
    {
        var e = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Default, Margin = new Padding(8, 10, 4, 0) };
        if (soluk) e.Appearance.ForeColor = Color.Gray;
        Controls.Add(e);
        return e;
    }

    public T Kutu<T>(T kontrol, int genislik) where T : Control
    {
        kontrol.Width = genislik;
        kontrol.Margin = new Padding(0, 4, 6, 6);
        Controls.Add(kontrol);
        return kontrol;
    }

    /// <summary>Satırı zorla sonlandırır (sonraki öğe yeni satırda başlar).</summary>
    public void SatirSonu()
    {
        if (Controls.Count > 0) SetFlowBreak(Controls[^1], true);
    }
}
