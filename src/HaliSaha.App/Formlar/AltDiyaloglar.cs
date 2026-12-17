using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using HaliSaha.App.Altyapi;
using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Services;

namespace HaliSaha.App.Formlar;

/// <summary>Rezervasyona ürün/ekipman ekleme iletişim kutusu.</summary>
public sealed class KalemEkleForm : KayitFormTemeli
{
    private sealed record UrunSecenegi(int Id, string Etiket, int Stok);

    private readonly RezervasyonServisi _servis;
    private readonly int _rezervasyonId;
    private readonly LookUpEdit _urun = new();
    private readonly SpinEdit _adet = SecenekYardimcisi.TamSayiKutusu(1, 1, 1);
    private readonly List<UrunSecenegi> _secenekler;

    public KalemEkleForm(RezervasyonServisi servis, UrunServisi urunler, int rezervasyonId)
        : base("Ürün / Ekipman Ekle", new Size(480, 190))
    {
        _servis = servis;
        _rezervasyonId = rezervasyonId;

        _secenekler = urunler.Listele()
            .Where(u => u.Aktif && u.Stok > 0)
            .OrderBy(u => u.Kategori).ThenBy(u => u.Ad)
            .Select(u => new UrunSecenegi(u.Id, $"{u.Ad}  —  {u.Fiyat:N0} ₺  (stok: {u.Stok})", u.Stok))
            .ToList();

        _urun.Properties.DataSource = _secenekler;
        _urun.Properties.DisplayMember = nameof(UrunSecenegi.Etiket);
        _urun.Properties.ValueMember = nameof(UrunSecenegi.Id);
        _urun.Properties.Columns.Add(new LookUpColumnInfo(nameof(UrunSecenegi.Etiket), "Ürün"));
        _urun.Properties.ShowHeader = false;
        _urun.Properties.NullText = "Ürün seçin...";
        _urun.EditValueChanged += (_, _) =>
        {
            var s = _secenekler.FirstOrDefault(x => x.Id == (_urun.EditValue as int?));
            _adet.Properties.MaxValue = s?.Stok ?? 1;
        };

        Alan("Ürün", _urun);
        Alan("Adet", _adet);

        Kural(_urun, v => v is int ? null : "Lütfen bir ürün seçin.");
    }

    protected override void Kaydet() => _servis.KalemEkle(_rezervasyonId, (int)_urun.EditValue, (int)_adet.Value);
}

/// <summary>Rezervasyon için ödeme alma iletişim kutusu.</summary>
public sealed class OdemeEkleForm : KayitFormTemeli
{
    private readonly RezervasyonServisi _servis;
    private readonly int _rezervasyonId;
    private readonly SpinEdit _tutar;
    private readonly ImageComboBoxEdit _yontem = SecenekYardimcisi.EnumKutusu(OdemeYontemi.Nakit);
    private readonly TextEdit _aciklama = new();

    public OdemeEkleForm(RezervasyonServisi servis, int rezervasyonId, decimal kalanTutar)
        : base("Ödeme Al", new Size(480, 250))
    {
        _servis = servis;
        _rezervasyonId = rezervasyonId;
        _tutar = SecenekYardimcisi.ParaKutusu(kalanTutar, Math.Max(kalanTutar, 0.01m));
        _aciklama.Properties.MaxLength = 200;

        Alan("Tutar", _tutar);
        _tutar.ToolTip = $"Kalan borç: {kalanTutar:N2} ₺";
        Alan("Yöntem", _yontem);
        Alan("Açıklama", _aciklama);
        _aciklama.Properties.NullValuePrompt = "isteğe bağlı, ör. kapora";
        _aciklama.Properties.NullValuePromptShowForEmptyValue = true;

        Kural(_tutar, v => Convert.ToDecimal(v ?? 0) > 0 ? null : "Tutar sıfırdan büyük olmalıdır.");
        TamamDugmesi.Text = "Ödemeyi Kaydet";
    }

    protected override void Kaydet() =>
        _servis.OdemeEkle(_rezervasyonId, _tutar.Value, SecenekYardimcisi.Oku<OdemeYontemi>(_yontem), _aciklama.Text);
}

/// <summary>Yapay zekanın hazırladığı metni gösterir; kullanıcı düzenleyip panoya kopyalayabilir.</summary>
public sealed class MesajOnizlemeForm : XtraForm
{
    private readonly MemoEdit _metin = new() { Dock = DockStyle.Fill };

    public MesajOnizlemeForm(string baslik, string metin)
    {
        Text = baslik;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 340);
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;

        _metin.Text = metin;
        _metin.Properties.ScrollBars = ScrollBars.Vertical;
        _metin.Properties.WordWrap = true;

        var kopyala = new SimpleButton { Text = "Panoya kopyala", Width = 140, Height = 32, Location = new Point(250, 10) };
        kopyala.ImageOptions.SvgImage = UiYardimcilari.Simge("outlook inspired/copy");
        kopyala.Click += (_, _) =>
        {
            Clipboard.SetText(_metin.Text);
            kopyala.Text = "Kopyalandı ✓";
        };
        var kapat = new SimpleButton { Text = "Kapat", Width = 100, Height = 32, Location = new Point(400, 10), DialogResult = DialogResult.OK };

        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 52 };
        alt.Controls.AddRange(new Control[] { kopyala, kapat });

        Controls.Add(_metin);
        Controls.Add(alt);
        AcceptButton = kapat;
    }
}
