using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Formlar;
using HaliSaha.Core.Interfaces;

namespace HaliSaha.App.Gorunumler;

/// <summary>
/// İşletme verisini bilen yapay zeka sohbet asistanı. Her soruda güncel işletme özeti (anonimleştirilmiş)
/// sistem talimatına eklenir; böylece asistan "yarın hangi saatler boş?" gibi sorulara gerçek veriyle yanıt verir.
/// </summary>
public sealed class AiAsistanView : XtraUserControl, IGorunum
{
    private const int EnFazlaGecmisMesaj = 12;

    private readonly Hizmetler _h;
    private readonly MemoEdit _sohbet = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit _girdi = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _gonder = new() { Text = "Gönder", Dock = DockStyle.Fill };
    private readonly LabelControl _durum = new() { Dock = DockStyle.Top, Height = 32, AllowHtmlString = true, Padding = new Padding(10, 8, 0, 0) };
    private readonly MarqueeProgressBarControl _bekleme = new() { Dock = DockStyle.Top, Height = 6, Visible = false };
    private readonly List<AiMesaji> _gecmis = new();
    private bool _mesgul;

    public string Baslik => "Yapay Zeka Asistanı";

    public AiAsistanView(Hizmetler h)
    {
        _h = h;
        Dock = DockStyle.Fill;

        _sohbet.Properties.ReadOnly = true;
        _sohbet.Properties.ScrollBars = ScrollBars.Vertical;
        _sohbet.Properties.WordWrap = true;
        _sohbet.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);
        _sohbet.Properties.Appearance.Options.UseFont = true;
        _sohbet.Properties.BorderStyle = BorderStyles.NoBorder;

        _girdi.Properties.NullValuePrompt = "Sorunuzu yazın (Ctrl+Enter ile gönderin)...";
        _girdi.Properties.NullValuePromptShowForEmptyValue = true;
        _girdi.Properties.Appearance.Font = new Font("Segoe UI", 10.5f);
        _girdi.Properties.Appearance.Options.UseFont = true;
        _girdi.KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await GonderAsync();
            }
        };

        _gonder.ImageOptions.SvgImage = UiYardimcilari.Simge("outlook inspired/arrowforward");
        _gonder.ImageOptions.SvgImageSize = new Size(18, 18);
        _gonder.Click += async (_, _) => await GonderAsync();

        // Hazır sorular
        var hizli = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(6, 6, 6, 0), WrapContents = true };
        foreach (var (metin, soru) in new[]
                 {
                     ("Yarın boş saatler", "Yarın hangi sahalarda hangi saatler boş? Akşam saatlerini öne çıkar."),
                     ("Bugünün özeti", "Bugünün programını ve tahsilat durumunu kısaca özetle."),
                     ("Haftalık değerlendirme", "Son 7 günün tahsilatını ve saha doluluğunu yorumla, bir iyileştirme önerisi ver."),
                     ("Doluluğu artır", "Doluluğu düşük sahaları ve saatleri belirle, doluluğu artırmak için 3 somut kampanya öner."),
                     ("Stok uyarısı", "Stoğu azalan ürünler hangileri? Sipariş vermem gerekenleri listele.")
                 })
        {
            var d = new SimpleButton { Text = metin, Height = 30, AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
            d.Click += async (_, _) => await GonderAsync(soru);
            hizli.Controls.Add(d);
        }

        var altPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 96, Padding = new Padding(6) };
        var gonderPaneli = new Panel { Dock = DockStyle.Right, Width = 130, Padding = new Padding(8, 0, 0, 0) };
        gonderPaneli.Controls.Add(_gonder);
        altPanel.Controls.Add(_girdi);
        altPanel.Controls.Add(gonderPaneli);

        var sohbetCercevesi = new GroupControl { Text = "Sohbet", Dock = DockStyle.Fill };
        sohbetCercevesi.Controls.Add(_sohbet);

        Controls.Add(sohbetCercevesi);
        Controls.Add(altPanel);
        Controls.Add(hizli);
        Controls.Add(_bekleme);
        Controls.Add(_durum);
    }

    public void Yenile()
    {
        _durum.Text = $"<color=green>●</color> Yerel yapay zeka (Ollama) — model: <b>{_h.Ai.ModelAdi}</b>. " +
                      "<color=gray>Ücretsiz ve anahtarsız; veriler bilgisayarınızdan çıkmaz. Ollama çalışmıyorsa sohbet sırasında uyarı verilir.</color>";

        if (_sohbet.Text.Length == 0)
            Ekle("Asistan", "Merhaba! Rezervasyonlar, boş saatler, tahsilat ve stok hakkında soru sorabilirsiniz. " +
                            "Müşteriye gönderilecek mesaj taslakları da hazırlayabilirim.");
    }

    private async Task GonderAsync(string? hazirSoru = null)
    {
        var soru = (hazirSoru ?? _girdi.Text).Trim();
        if (soru.Length == 0 || _mesgul) return;

        _girdi.Text = "";
        Ekle("Siz", soru);
        _gecmis.Add(new AiMesaji(AiRol.Kullanici, soru));
        MesguIsaretle(true);
        try
        {
            // Veritabanı okuması arayüzü dondurmasın diye arka planda yapılır.
            var baglam = await Task.Run(() => _h.AiBaglam.Olustur());
            var sistem = _h.AiBaglam.SistemTalimati() + "\n\n=== İŞLETME VERİSİ ===\n" + baglam;
            var gecmis = _gecmis.TakeLast(EnFazlaGecmisMesaj).ToList();

            var yanit = await _h.Ai.SohbetEtAsync(sistem, gecmis);
            _gecmis.Add(new AiMesaji(AiRol.Asistan, yanit));
            Ekle("Asistan", yanit);
        }
        catch (Exception ex)
        {
            _gecmis.RemoveAt(_gecmis.Count - 1); // Yanıtsız kalan soru geçmişi bozmasın.
            Ekle("Sistem", "⚠ " + ex.Message);
        }
        finally
        {
            MesguIsaretle(false);
        }
    }

    private void MesguIsaretle(bool mesgul)
    {
        _mesgul = mesgul;
        _gonder.Enabled = !mesgul;
        _bekleme.Visible = mesgul;
        if (mesgul) _bekleme.Properties.Stopped = false;
        _gonder.Text = mesgul ? "Düşünüyor..." : "Gönder";
    }

    private void Ekle(string kim, string metin)
    {
        _sohbet.Text += (_sohbet.Text.Length == 0 ? "" : "\r\n\r\n") + $"{kim}:\r\n{metin}";
        _sohbet.SelectionStart = _sohbet.Text.Length;
        _sohbet.ScrollToCaret();
    }
}
