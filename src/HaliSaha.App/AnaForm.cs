using DevExpress.LookAndFeel;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Formlar;
using HaliSaha.App.Gorunumler;

namespace HaliSaha.App;

/// <summary>
/// Ana pencere: üstte DevExpress Ribbon, solda AccordionControl menüsü, ortada seçilen sayfa (UserControl).
/// Sayfalar ilk açıldıklarında oluşturulur ve sonraki açılışlarda yeniden kullanılır.
/// </summary>
public sealed class AnaForm : RibbonForm
{
    private readonly Hizmetler _h;
    private readonly RibbonControl _ribbon = new();
    private readonly RibbonStatusBar _durumCubugu = new();
    private readonly AccordionControl _menu = new() { Dock = DockStyle.Left, Width = 240 };
    private readonly PanelControl _icerik = new() { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
    private readonly Dictionary<string, Func<Control>> _fabrikalar = new();
    private readonly Dictionary<string, Control> _acilanlar = new();
    private readonly Dictionary<string, AccordionControlElement> _menuOgeleri = new();
    private BarStaticItem _aiDurumu = null!;
    private string? _aktifAnahtar;

    public AnaForm(Hizmetler h, string? baslangicSayfasi = null)
    {
        _h = h;
        Text = "Halı Saha Otomasyonu";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1440, 860);
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1180, 720);
        KeyPreview = true;

        RibbonuKur();
        MenuyuKur();

        Controls.Add(_icerik);
        Controls.Add(_menu);
        Controls.Add(_durumCubugu);
        Controls.Add(_ribbon);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.F5) { AktifSayfayiYenile(); e.Handled = true; }
        };

        Load += (_, _) => SayfaAc(baslangicSayfasi is not null && _fabrikalar.ContainsKey(baslangicSayfasi)
            ? baslangicSayfasi
            : "panel");
    }

    // ------------------------------------------------------------------ Ribbon

    private void RibbonuKur()
    {
        _ribbon.RibbonStyle = RibbonControlStyle.Office2019;
        _ribbon.ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False;
        _ribbon.ShowExpandCollapseButton = DevExpress.Utils.DefaultBoolean.False;
        _ribbon.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;
        _ribbon.Dock = DockStyle.Top;

        BarButtonItem Buton(string metin, string simge, ItemClickEventHandler tikla, string? ipucu = null)
        {
            var b = new BarButtonItem(_ribbon.Manager, metin)
            {
                RibbonStyle = RibbonItemStyles.SmallWithText,
                Hint = ipucu
            };
            b.ImageOptions.SvgImage = UiYardimcilari.Simge(simge);
            b.ItemClick += tikla;
            return b;
        }

        var yeni = Buton("Yeni rezervasyon", "scheduling/newappointment", (_, _) => YeniRezervasyon(),
            "Seçili sayfadan bağımsız olarak yeni rezervasyon oluşturur");
        var yenile = Buton("Yenile (F5)", "icon builder/actions_refresh", (_, _) => AktifSayfayiYenile());
        var bugun = Buton("Takvimi aç", "outlook inspired/today", (_, _) =>
        {
            SayfaAc("takvim");
        });
        var ayarlar = Buton("Ayarlar", "setup/properties", (_, _) => AyarlariAc(),
            "Yapay zeka (Ollama) adresi ve model");
        var hakkinda = Buton("Hakkında", "outlook inspired/about", (_, _) => Hakkinda());

        var sayfa = new RibbonPage("Ana sayfa");
        var gRez = new RibbonPageGroup("Rezervasyon");
        gRez.ItemLinks.Add(yeni);
        gRez.ItemLinks.Add(bugun);
        var gGorunum = new RibbonPageGroup("Görünüm");
        gGorunum.ItemLinks.Add(yenile);
        var gTema = new RibbonPageGroup("Tema");
        var tema = new SkinDropDownButtonItem(_ribbon.Manager) { Caption = "Görünüm teması", RibbonStyle = RibbonItemStyles.SmallWithText };
        var palet = new SkinPaletteDropDownButtonItem(_ribbon.Manager) { Caption = "Renk paleti", RibbonStyle = RibbonItemStyles.SmallWithText };
        gTema.ItemLinks.Add(tema);
        gTema.ItemLinks.Add(palet);
        var gUygulama = new RibbonPageGroup("Uygulama");
        gUygulama.ItemLinks.Add(ayarlar);
        gUygulama.ItemLinks.Add(hakkinda);
        sayfa.Groups.AddRange(new[] { gRez, gGorunum, gTema, gUygulama });
        _ribbon.Pages.Add(sayfa);

        // Durum çubuğu
        _durumCubugu.Ribbon = _ribbon;
        var veritabani = new BarStaticItem { Caption = "Veritabanı: SQLite (EF Core)" };
        _aiDurumu = new BarStaticItem { Caption = AiMetni() };
        var tarih = new BarStaticItem { Caption = DateTime.Now.ToString("dd MMMM yyyy dddd", UiYardimcilari.Kultur) };
        _ribbon.Manager.Items.AddRange(new BarItem[] { veritabani, _aiDurumu, tarih });
        _durumCubugu.ItemLinks.Add(veritabani);
        _durumCubugu.ItemLinks.Add(_aiDurumu);
        _durumCubugu.ItemLinks.Add(tarih);

        // Seçilen temayı kaydet
        UserLookAndFeel.Default.StyleChanged += (_, _) =>
        {
            _h.Ayarlar.Tema = UserLookAndFeel.Default.ActiveSkinName;
            try { _h.Ayarlar.Kaydet(); } catch (IOException) { }
        };
    }

    private string AiMetni() => $"Yapay zeka: Ollama ({_h.Ai.ModelAdi})";

    // ------------------------------------------------------------------ Menü ve sayfalar

    private void MenuyuKur()
    {
        _menu.AllowItemSelection = true;
        _menu.ExpandElementMode = ExpandElementMode.Multiple;

        void Grup(string baslik, params (string anahtar, string metin, string simge, Func<Control> uret)[] ogeler)
        {
            var grup = new AccordionControlElement(ElementStyle.Group) { Text = baslik, Expanded = true };
            foreach (var (anahtar, metin, simge, uret) in ogeler)
            {
                var oge = new AccordionControlElement(ElementStyle.Item) { Text = metin, Tag = anahtar };
                oge.ImageOptions.SvgImage = UiYardimcilari.Simge(simge);
                grup.Elements.Add(oge);
                _fabrikalar[anahtar] = uret;
                _menuOgeleri[anahtar] = oge;
            }
            _menu.Elements.Add(grup);
        }

        Grup("Genel",
            ("panel", "Panel", "business objects/bo_dashboard", () => new DashboardView(_h)),
            ("takvim", "Rezervasyon takvimi", "business objects/bo_scheduler", () => new TakvimView(_h)),
            ("rezervasyonlar", "Rezervasyon listesi", "business objects/bo_appointment", () => new RezervasyonListeView(_h)));
        Grup("Kayıtlar",
            ("musteriler", "Müşteriler", "business objects/bo_customer", () => new MusteriListeView(_h)),
            ("sahalar", "Sahalar", "icon builder/business_target", () => new SahaListeView(_h)),
            ("urunler", "Kantin / ekipman", "business objects/bo_product", () => new UrunListeView(_h)));
        Grup("Mali",
            ("odemeler", "Ödemeler", "outlook inspired/payment", () => new OdemeListeView(_h)),
            ("raporlar", "Raporlar", "business objects/bo_report", () => new RaporView(_h)));
        Grup("Yapay zeka",
            ("asistan", "Akıllı asistan", "miscellaneous/ai", () => new AiAsistanView(_h)));

        _menu.ElementClick += (_, e) =>
        {
            if (e.Element.Tag is string anahtar) SayfaAc(anahtar);
        };
    }

    public IReadOnlyList<string> SayfaAnahtarlari => _fabrikalar.Keys.ToList();

    public void SayfayaGit(string anahtar) => SayfaAc(anahtar);

    private void SayfaAc(string anahtar)
    {
        if (!_fabrikalar.TryGetValue(anahtar, out var uret)) return;

        if (!_acilanlar.TryGetValue(anahtar, out var sayfa))
        {
            sayfa = uret();
            sayfa.Dock = DockStyle.Fill;
            _acilanlar[anahtar] = sayfa;
        }

        _icerik.SuspendLayout();
        _icerik.Controls.Clear();
        _icerik.Controls.Add(sayfa);
        _icerik.ResumeLayout();
        _aktifAnahtar = anahtar;

        if (_menuOgeleri.TryGetValue(anahtar, out var oge)) _menu.SelectedElement = oge;
        if (sayfa is IGorunum g)
        {
            Text = $"Halı Saha Otomasyonu — {g.Baslik}";
            g.Yenile();
        }
        _aiDurumu.Caption = AiMetni();
    }

    private void AktifSayfayiYenile()
    {
        if (_aktifAnahtar != null && _acilanlar.TryGetValue(_aktifAnahtar, out var s) && s is IGorunum g) g.Yenile();
    }

    // ------------------------------------------------------------------ Komutlar

    private void YeniRezervasyon()
    {
        using var form = new RezervasyonForm(_h);
        form.ShowDialog(this);
        if (form.Degisti) AktifSayfayiYenile();
    }

    private void AyarlariAc()
    {
        using var form = new AyarlarForm(_h.Ayarlar);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _aiDurumu.Caption = AiMetni();
            if (_aktifAnahtar == "asistan") AktifSayfayiYenile();
        }
    }

    private void Hakkinda() =>
        UiYardimcilari.Bilgi(this,
            "Halı Saha Otomasyonu\n\n" +
            "Nesne Tabanlı Programlama dönem projesi.\n" +
            "C# • .NET • DevExpress WinForms • Entity Framework Core (SQLite) • Ollama (yerel yapay zeka)\n\n" +
            "Katmanlar: Arayüz (HaliSaha.App) → İş mantığı (HaliSaha.Core) → Veri erişimi (HaliSaha.Data)",
            "Hakkında");
}
