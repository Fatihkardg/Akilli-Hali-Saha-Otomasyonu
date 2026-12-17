using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using HaliSaha.App.Altyapi;

namespace HaliSaha.App.Formlar;

/// <summary>
/// Tüm kayıt iletişim kutularının ortak iskeleti (soyut sınıf): DevExpress LayoutControl, doğrulama sağlayıcısı
/// ve Kaydet/Vazgeç düğmeleri burada; türetilmiş formlar yalnızca alanları ve Kaydet() işlemini tanımlar.
/// </summary>
public abstract class KayitFormTemeli : XtraForm
{
    protected LayoutControl Duzen { get; } = new() { Dock = DockStyle.Fill };
    protected DXValidationProvider Dogrulama { get; } = new() { ValidationMode = ValidationMode.Manual };
    protected SimpleButton TamamDugmesi { get; } = new() { Text = "Kaydet", Width = 130, Height = 34 };
    protected SimpleButton VazgecDugmesi { get; } = new() { Text = "Vazgeç", Width = 100, Height = 34 };

    protected KayitFormTemeli(string baslik, Size istemciBoyutu)
    {
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = istemciBoyutu;

        TamamDugmesi.ImageOptions.SvgImage = UiYardimcilari.Simge("outlook inspired/save");
        VazgecDugmesi.DialogResult = DialogResult.Cancel;

        // Düğmeler sağa yaslı akış paneline konur (Anchor yerine Dock: yeniden boyutlanmada kaymaz).
        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            Padding = new Padding(0, 9, 12, 0),
            WrapContents = false
        };
        TamamDugmesi.Margin = new Padding(0, 0, 8, 0);
        VazgecDugmesi.Margin = new Padding(0);
        dugmeler.Controls.AddRange(new Control[] { TamamDugmesi, VazgecDugmesi });

        var altPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 54 };
        altPanel.Controls.Add(dugmeler);

        Duzen.Root.GroupBordersVisible = false;
        Duzen.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(10);
        Controls.Add(Duzen);
        Controls.Add(altPanel);

        AcceptButton = TamamDugmesi;
        CancelButton = VazgecDugmesi;
        TamamDugmesi.Click += (_, _) => TamamTiklandi();
    }

    /// <summary>Doğrulama geçtikten sonra çağrılır; hata durumunda HaliSahaException fırlatabilir.</summary>
    protected abstract void Kaydet();

    protected virtual void TamamTiklandi()
    {
        if (!Dogrulama.Validate()) return;
        if (UiYardimcilari.Calistir(this, Kaydet))
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    protected LayoutControlItem Alan(string baslik, Control kontrol)
    {
        var oge = Duzen.AddItem(baslik, kontrol);
        oge.TextLocation = DevExpress.Utils.Locations.Left;
        oge.TextSize = new Size(110, 0);
        return oge;
    }

    /// <summary>Alana özel bir doğrulama kuralı bağlar. Delege hata metni döndürürse alan geçersiz sayılır.</summary>
    protected void Kural(Control kontrol, Func<object?, string?> dogrula) =>
        Dogrulama.SetValidationRule(kontrol, new OzelKural(dogrula));

    protected void Zorunlu(Control kontrol, string mesaj) =>
        Kural(kontrol, v => v is null || (v is string s && string.IsNullOrWhiteSpace(s)) ? mesaj : null);

    private sealed class OzelKural : ValidationRule
    {
        private readonly Func<object?, string?> _dogrula;
        public OzelKural(Func<object?, string?> dogrula) => _dogrula = dogrula;

        public override bool Validate(Control control, object value)
        {
            var hata = _dogrula(value);
            if (hata is null) return true;
            ErrorText = hata;
            return false;
        }
    }
}
