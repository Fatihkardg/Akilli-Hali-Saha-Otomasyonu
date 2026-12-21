using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraTab;
using HaliSaha.App.Altyapi;
using HaliSaha.Core;
using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Interfaces;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Formlar;

/// <summary>
/// Rezervasyon oluşturma/düzenleme ekranı. Yeni kayıtta başlangıç saati yalnızca sahanın boş saatlerinden seçilebilir;
/// fiyat seçime göre canlı hesaplanır. Kayıttan sonra ürün ve ödeme sekmeleri açılır.
/// </summary>
public sealed class RezervasyonForm : XtraForm
{
    private readonly Hizmetler _h;
    private int? _id;

    private readonly LookUpEdit _saha = new();
    private readonly SearchLookUpEdit _musteri = new();
    private readonly DateEdit _tarih = new();
    private readonly ComboBoxEdit _baslangic = new();
    private readonly ImageComboBoxEdit _sure = new();
    private readonly ImageComboBoxEdit _durum = SecenekYardimcisi.EnumKutusu(RezervasyonDurumu.Onaylandi);
    private readonly MemoEdit _notlar = new();
    private readonly LabelControl _fiyatEtiketi = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None, Height = 44 };
    private readonly LabelControl _ozet = new() { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None, Dock = DockStyle.Fill };

    private readonly XtraTabControl _sekmeler = new() { Dock = DockStyle.Fill };
    private readonly GridControl _kalemGrid = new() { Dock = DockStyle.Fill };
    private readonly GridControl _odemeGrid = new() { Dock = DockStyle.Fill };
    private readonly SimpleButton _kaydet = new() { Text = "Kaydet", Width = 120, Height = 32 };
    private readonly SimpleButton _kapat = new() { Text = "Kapat", Width = 100, Height = 32 };
    private readonly SimpleButton _aiMesaj = new() { Text = "AI hatırlatma mesajı", Width = 180, Height = 32 };

    private List<Saha> _sahalar = new();
    private List<Musteri> _musteriler = new();
    private bool _yukleniyor;
    private DateTime? _mevcutBaslangic;
    private int? _mevcutSahaId;

    /// <summary>Form açıkken veri değiştiyse true (çağıran liste yenilemeli).</summary>
    public bool Degisti { get; private set; }

    public RezervasyonForm(Hizmetler h, int? rezervasyonId = null, DateTime? baslangic = null, int? sahaId = null)
    {
        _h = h;
        _id = rezervasyonId;

        Text = "Rezervasyon";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(900, 740);
        MinimumSize = new Size(900, 740);
        ShowInTaskbar = false;
        MinimizeBox = false;

        KurulumYap();
        VerileriYukle(baslangic, sahaId);
    }

    // ------------------------------------------------------------------ arayüz kurulumu

    private void KurulumYap()
    {
        var duzen = new LayoutControl { Dock = DockStyle.Top, Height = 262 };
        duzen.Root.GroupBordersVisible = false;
        duzen.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(8);

        _saha.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Saha"));
        _saha.Properties.Columns.Add(new LookUpColumnInfo("Tur", "Tür", 50));
        _saha.Properties.Columns.Add(new LookUpColumnInfo("KapasiteMetni", "Kapasite", 55));
        _saha.Properties.DisplayMember = "Ad";
        _saha.Properties.ValueMember = "Id";
        _saha.Properties.NullText = "Saha seçin...";
        _saha.Properties.PopupWidth = 360;

        _musteri.Properties.DisplayMember = "AdSoyad";
        _musteri.Properties.ValueMember = "Id";
        _musteri.Properties.NullText = "Müşteri ara veya seçin...";
        _musteri.Properties.PopupFormSize = new Size(420, 280);
        _musteri.Properties.View.Columns.AddVisible("AdSoyad", "Ad Soyad");
        _musteri.Properties.View.Columns.AddVisible("TelefonGosterim", "Telefon");
        _musteri.Properties.View.OptionsView.ShowGroupPanel = false;
        _musteri.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Plus) { ToolTip = "Yeni müşteri ekle" });
        _musteri.ButtonClick += YeniMusteriEkle;

        _tarih.Properties.MinValue = DateTime.Today.AddYears(-1);
        _tarih.Properties.CalendarTimeProperties.Buttons.Clear();
        _tarih.DateTime = DateTime.Today;

        foreach (var dk in new[] { 60, 90, 120, 150, 180 })
            _sure.Properties.Items.Add(new ImageComboBoxItem($"{dk / 60.0:0.#} saat ({dk} dk)", dk, -1));
        _sure.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _sure.EditValue = 60;

        _baslangic.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _baslangic.Properties.NullText = "Boş saat seçin...";
        _durum.Properties.Items.RemoveAt(_durum.Properties.Items.Count - 1); // "İptal" listeden Durum menüsüyle yapılır
        _notlar.Properties.MaxLength = 500;

        const DevExpress.Utils.Locations ust = DevExpress.Utils.Locations.Top;
        var sahaO = duzen.AddItem("Saha", _saha); sahaO.TextLocation = ust;
        var musteriO = duzen.AddItem("Müşteri", _musteri); musteriO.TextLocation = ust;
        musteriO.Move(sahaO, DevExpress.XtraLayout.Utils.InsertType.Right);

        var tarihO = duzen.AddItem("Tarih", _tarih); tarihO.TextLocation = ust;
        var sureO = duzen.AddItem("Süre", _sure); sureO.TextLocation = ust;
        sureO.Move(tarihO, DevExpress.XtraLayout.Utils.InsertType.Right);
        var basO = duzen.AddItem("Başlangıç (boş saatler)", _baslangic); basO.TextLocation = ust;
        basO.Move(sureO, DevExpress.XtraLayout.Utils.InsertType.Right);
        var durumO = duzen.AddItem("Durum", _durum); durumO.TextLocation = ust;
        durumO.Move(basO, DevExpress.XtraLayout.Utils.InsertType.Right);

        var notOgesi = duzen.AddItem("Notlar", _notlar);
        notOgesi.TextLocation = ust;
        _notlar.Height = 45;

        var fiyatPaneli = new PanelControl { Dock = DockStyle.Top, Height = 54, Padding = new Padding(10, 6, 10, 6) };
        _fiyatEtiketi.Dock = DockStyle.Fill;
        fiyatPaneli.Controls.Add(_fiyatEtiketi);

        // Sekmeler: Ürünler ve Ödemeler
        var urunSayfasi = _sekmeler.TabPages.Add("Ürünler / Ekipman");
        var odemeSayfasi = _sekmeler.TabPages.Add("Ödemeler");
        urunSayfasi.Controls.Add(_kalemGrid);
        urunSayfasi.Controls.Add(AltAracCubugu(
            ("Ürün Ekle", "outlook inspired/newproduct", UrunEkle),
            ("Sil", "outlook inspired/delete", KalemSil)));
        odemeSayfasi.Controls.Add(_odemeGrid);
        odemeSayfasi.Controls.Add(AltAracCubugu(
            ("Ödeme Al", "outlook inspired/payment", OdemeAl),
            ("Ödemeyi Sil", "outlook inspired/delete", OdemeSil)));

        GridKurulumu(_kalemGrid, v =>
        {
            Kolon(v, "UrunAdi", "Ürün", 200);
            Kolon(v, "Adet", "Adet", 60);
            Kolon(v, "BirimFiyat", "Birim fiyat", 100, UiYardimcilari.ParaBicimi);
            var tutar = Kolon(v, "Tutar", "Tutar", 110, UiYardimcilari.ParaBicimi);
            ToplamEkle(tutar);
        });
        GridKurulumu(_odemeGrid, v =>
        {
            Kolon(v, "Tarih", "Tarih", 140, "dd.MM.yyyy HH:mm");
            var tutar = Kolon(v, "Tutar", "Tutar", 110, UiYardimcilari.ParaBicimi);
            Kolon(v, "YontemMetni", "Yöntem", 100);
            Kolon(v, "Aciklama", "Açıklama", 200);
            ToplamEkle(tutar);
        });

        var ozetPaneli = new PanelControl { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(10, 6, 10, 4) };
        ozetPaneli.Controls.Add(_ozet);

        var altPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 52, BorderStyle = BorderStyles.NoBorder };
        _aiMesaj.ImageOptions.SvgImage = UiYardimcilari.Simge("miscellaneous/ai");
        _aiMesaj.ImageOptions.SvgImageSize = new Size(18, 18);
        _aiMesaj.ToolTip = "Müşteriye gönderilebilecek kısa bir hatırlatma mesajını yapay zekaya yazdırır.";
        _kaydet.ImageOptions.SvgImage = UiYardimcilari.Simge("outlook inspired/save");
        _kaydet.ImageOptions.SvgImageSize = new Size(18, 18);
        var sagButonlar = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 10, 10, 0) };
        sagButonlar.Controls.AddRange(new Control[] { _kaydet, _kapat });
        var solButonlar = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, Padding = new Padding(12, 10, 0, 0) };
        solButonlar.Controls.Add(_aiMesaj);
        altPanel.Controls.Add(solButonlar);
        altPanel.Controls.Add(sagButonlar);

        Controls.Add(_sekmeler);
        Controls.Add(ozetPaneli);
        Controls.Add(fiyatPaneli);
        Controls.Add(duzen);
        Controls.Add(altPanel);

        _kaydet.Click += (_, _) => KaydetTiklandi();
        _kapat.Click += (_, _) => Close();
        _aiMesaj.Click += async (_, _) => await HatirlatmaMesajiYazAsync();
        _saha.EditValueChanged += (_, _) => SlotlariYenile();
        _tarih.EditValueChanged += (_, _) => SlotlariYenile();
        _sure.EditValueChanged += (_, _) => SlotlariYenile();
        _baslangic.EditValueChanged += (_, _) => FiyatiGuncelle();
        _musteri.EditValueChanged += (_, _) => FiyatiGuncelle();
        FormClosing += (_, _) => DialogResult = Degisti ? DialogResult.OK : DialogResult.Cancel;
    }

    /// <summary>DevExpress HTML etiketleri için yalnızca &amp; &lt; &gt; kaçırılır (WebUtility Türkçe karakterleri bozar).</summary>
    private static string Kacis(string metin) => metin.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static PanelControl AltAracCubugu(params (string metin, string simge, Action islem)[] dugmeler)
    {
        var panel = new PanelControl { Dock = DockStyle.Top, Height = 42, BorderStyle = BorderStyles.NoBorder };
        var x = 6;
        foreach (var (metin, simge, islem) in dugmeler)
        {
            var d = new SimpleButton { Text = metin, Location = new Point(x, 6), Width = 130, Height = 30 };
            d.ImageOptions.SvgImage = UiYardimcilari.Simge(simge);
            d.ImageOptions.SvgImageSize = new Size(16, 16);
            d.Click += (_, _) => islem();
            panel.Controls.Add(d);
            x += 128;
        }
        return panel;
    }

    private static void GridKurulumu(GridControl grid, Action<GridView> kolonlar)
    {
        var v = new GridView(grid);
        grid.MainView = v;
        grid.ViewCollection.Add(v);
        v.OptionsBehavior.Editable = false;
        v.OptionsView.ShowGroupPanel = false;
        v.OptionsView.ShowFooter = true;
        v.OptionsView.EnableAppearanceEvenRow = true;
        kolonlar(v);
    }

    private static DevExpress.XtraGrid.Columns.GridColumn Kolon(GridView v, string alan, string baslik, int genislik, string? bicim = null)
    {
        var k = v.Columns.AddVisible(alan, baslik);
        k.Width = genislik;
        if (bicim != null)
        {
            k.DisplayFormat.FormatType = FormatType.Custom;
            k.DisplayFormat.FormatString = bicim;
        }
        return k;
    }

    private static void ToplamEkle(DevExpress.XtraGrid.Columns.GridColumn kolon)
    {
        kolon.SummaryItem.SummaryType = SummaryItemType.Sum;
        kolon.SummaryItem.DisplayFormat = "Toplam: {0:#,##0.00} ₺";
    }

    // ------------------------------------------------------------------ veri

    private void VerileriYukle(DateTime? baslangic, int? sahaId)
    {
        _yukleniyor = true;
        try
        {
            _sahalar = _h.Sahalar.Listele().Where(s => s.Aktif || s.Id == sahaId).OrderBy(s => s.Ad).ToList();
            _musteriler = _h.Musteriler.Listele().OrderBy(m => m.Ad).ThenBy(m => m.Soyad).ToList();
            _saha.Properties.DataSource = _sahalar;
            _musteri.Properties.DataSource = _musteriler;

            if (_id is int id)
            {
                var d = _h.Rezervasyonlar.DetayGetir(id);
                var o = d.Ozet;
                // Pasif saha/müşteri düzenleme sırasında da listede görünsün.
                if (_sahalar.All(s => s.Id != o.SahaId))
                    _sahalar.Add(_h.Sahalar.Getir(o.SahaId));
                if (_musteriler.All(m => m.Id != o.MusteriId))
                    _musteriler.Add(_h.Musteriler.Getir(o.MusteriId));
                _saha.Properties.DataSource = _sahalar.OrderBy(s => s.Ad).ToList();
                _musteri.Properties.DataSource = _musteriler.OrderBy(m => m.Ad).ToList();

                _saha.EditValue = o.SahaId;
                _musteri.EditValue = o.MusteriId;
                _tarih.DateTime = o.Baslangic.Date;
                _sure.EditValue = (int)(o.Bitis - o.Baslangic).TotalMinutes;
                _durum.EditValue = o.Durum == RezervasyonDurumu.Iptal ? RezervasyonDurumu.Beklemede : o.Durum;
                _notlar.Text = o.Notlar;
                _mevcutBaslangic = o.Baslangic;
                _mevcutSahaId = o.SahaId;
                Text = $"Rezervasyon #{o.Id}";
                if (o.Durum == RezervasyonDurumu.Iptal) Text += "  (İPTAL EDİLMİŞ)";
            }
            else
            {
                Text = "Yeni Rezervasyon";
                var ilkSaha = sahaId ?? _sahalar.FirstOrDefault()?.Id;
                if (ilkSaha != null) _saha.EditValue = ilkSaha;
                _tarih.DateTime = (baslangic ?? DateTime.Now).Date;
            }
        }
        finally
        {
            _yukleniyor = false;
        }

        SlotlariYenile(tercihEdilen: baslangic ?? _mevcutBaslangic);
        DetaySekmeleriniYenile();
    }

    private void SlotlariYenile() => SlotlariYenile(null);

    private void SlotlariYenile(DateTime? tercihEdilen)
    {
        if (_yukleniyor) return;
        var onceki = tercihEdilen ?? ParseBaslangic();

        _yukleniyor = true;
        try
        {
            _baslangic.Properties.Items.Clear();
            if (_saha.EditValue is not int sahaId || _sure.EditValue is not int sure)
            {
                _baslangic.EditValue = null;
                return;
            }

            var gun = _tarih.DateTime.Date;
            // Düzenlenen rezervasyon kendi saatleriyle çakışmış sayılmaz; böylece saatini kaydırabilir.
            var bos = _h.Rezervasyonlar.BosSaatler(sahaId, gun, sure, _id).ToList();

            foreach (var t in bos) _baslangic.Properties.Items.Add(t.ToString("HH:mm"));
            _baslangic.EditValue = onceki is DateTime o && o.Date == gun && bos.Contains(o)
                ? o.ToString("HH:mm")
                : null;
        }
        finally
        {
            _yukleniyor = false;
        }
        FiyatiGuncelle();
    }

    private DateTime? ParseBaslangic() =>
        _baslangic.EditValue is string s && TimeSpan.TryParse(s, out var ts) ? _tarih.DateTime.Date + ts : null;

    private RezervasyonIstegi? IstekOlustur()
    {
        if (_saha.EditValue is not int sahaId || _musteri.EditValue is not int musteriId
            || _sure.EditValue is not int sure || ParseBaslangic() is not DateTime bas)
            return null;

        return new RezervasyonIstegi
        {
            SahaId = sahaId,
            MusteriId = musteriId,
            Baslangic = bas,
            Bitis = bas.AddMinutes(sure),
            Durum = SecenekYardimcisi.Oku<RezervasyonDurumu>(_durum),
            Notlar = string.IsNullOrWhiteSpace(_notlar.Text) ? null : _notlar.Text.Trim()
        };
    }

    private void FiyatiGuncelle()
    {
        if (_yukleniyor) return;
        var istek = IstekOlustur();
        if (istek is null)
        {
            _fiyatEtiketi.Text = "<color=gray>Saha, müşteri ve boş bir saat seçildiğinde fiyat burada görünür.</color>";
            return;
        }
        try
        {
            var f = _h.Rezervasyonlar.FiyatOnizle(istek);
            _fiyatEtiketi.Text =
                $"<size=+3><b>Saha ücreti: {f.Toplam:N0} ₺</b></size>   <color=gray>(liste fiyatı {f.TemelUcret:N0} ₺)</color><br>" +
                $"<color=gray>{Kacis(f.Ozet)}</color>";
        }
        catch (Exception ex)
        {
            _fiyatEtiketi.Text = $"<color=red>{Kacis(ex.Message)}</color>";
        }
    }

    private void DetaySekmeleriniYenile()
    {
        var kayitli = _id is not null;
        _sekmeler.Enabled = kayitli;
        _aiMesaj.Enabled = kayitli;

        if (!kayitli)
        {
            _kalemGrid.DataSource = null;
            _odemeGrid.DataSource = null;
            _ozet.Text = "<color=gray>Ürün ve ödeme işlemleri için önce rezervasyonu kaydedin.</color>";
            return;
        }

        var d = _h.Rezervasyonlar.DetayGetir(_id!.Value);
        _kalemGrid.DataSource = d.Kalemler.ToList();
        _odemeGrid.DataSource = d.Odemeler.ToList();
        var o = d.Ozet;
        var kalanRenk = o.KalanTutar > 0 ? "red" : "green";
        _ozet.Text =
            $"Saha: <b>{o.SahaUcreti:N0} ₺</b>   +   Ürünler: <b>{o.UrunTutari:N0} ₺</b>   =   Toplam: <b>{o.ToplamTutar:N0} ₺</b>      " +
            $"Ödenen: <b>{o.OdenenTutar:N0} ₺</b>      Kalan: <b><color={kalanRenk}>{o.KalanTutar:N0} ₺</color></b>";
    }

    // ------------------------------------------------------------------ olaylar

    private void KaydetTiklandi()
    {
        var istek = IstekOlustur();
        if (_saha.EditValue is not int) { Uyari("Lütfen bir saha seçin.", _saha); return; }
        if (_musteri.EditValue is not int) { Uyari("Lütfen bir müşteri seçin.", _musteri); return; }
        if (istek is null) { Uyari("Lütfen boş saatlerden bir başlangıç saati seçin.", _baslangic); return; }

        var basarili = UiYardimcilari.Calistir(this, () =>
        {
            if (_id is int id) _h.Rezervasyonlar.Guncelle(id, istek);
            else _id = _h.Rezervasyonlar.Olustur(istek).Id;
        });
        if (!basarili) { SlotlariYenile(); return; }

        Degisti = true;
        _mevcutBaslangic = istek.Baslangic;
        _mevcutSahaId = istek.SahaId;
        Text = $"Rezervasyon #{_id}";
        SlotlariYenile(istek.Baslangic);
        DetaySekmeleriniYenile();
        _kaydet.Text = "Kaydedildi ✓";
        var zamanlayici = new System.Windows.Forms.Timer { Interval = 1800 };
        zamanlayici.Tick += (_, _) => { _kaydet.Text = "Kaydet"; zamanlayici.Dispose(); };
        zamanlayici.Start();
    }

    private void Uyari(string mesaj, Control odak)
    {
        XtraMessageBox.Show(this, mesaj, "Eksik bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        odak.Focus();
    }

    private void YeniMusteriEkle(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button.Kind != ButtonPredefines.Plus) return;
        using var form = new MusteriForm(_h.Musteriler);
        if (form.ShowDialog(this) != DialogResult.OK) return;

        _musteriler = _h.Musteriler.Listele().OrderBy(m => m.Ad).ThenBy(m => m.Soyad).ToList();
        _musteri.Properties.DataSource = _musteriler;
        _musteri.EditValue = form.Sonuc.Id;
    }

    private void UrunEkle()
    {
        if (_id is not int id) return;
        using var form = new KalemEkleForm(_h.Rezervasyonlar, _h.Urunler, id);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Degisti = true;
        DetaySekmeleriniYenile();
    }

    private void KalemSil()
    {
        if (((GridView)_kalemGrid.MainView).GetFocusedRow() is not KalemSatiri k) return;
        if (!UiYardimcilari.Onay(this, $"'{k.UrunAdi}' kalemi silinsin mi? Stok iade edilir.")) return;
        if (UiYardimcilari.Calistir(this, () => _h.Rezervasyonlar.KalemSil(k.Id)))
        {
            Degisti = true;
            DetaySekmeleriniYenile();
        }
    }

    private void OdemeAl()
    {
        if (_id is not int id) return;
        var kalan = _h.Rezervasyonlar.DetayGetir(id).Ozet.KalanTutar;
        if (kalan <= 0)
        {
            UiYardimcilari.Bilgi(this, "Bu rezervasyonun borcu kalmadı.");
            return;
        }
        using var form = new OdemeEkleForm(_h.Rezervasyonlar, id, kalan);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Degisti = true;
        DetaySekmeleriniYenile();
    }

    private void OdemeSil()
    {
        if (((GridView)_odemeGrid.MainView).GetFocusedRow() is not OdemeSatiri o) return;
        if (!UiYardimcilari.Onay(this, $"{o.Tutar:N2} ₺ tutarındaki ödeme kaydı silinsin mi?")) return;
        if (UiYardimcilari.Calistir(this, () => _h.Rezervasyonlar.OdemeSil(o.Id)))
        {
            Degisti = true;
            DetaySekmeleriniYenile();
        }
    }

    private async Task HatirlatmaMesajiYazAsync()
    {
        if (_id is not int id) return;
        var d =_h.Rezervasyonlar.DetayGetir(id).Ozet;
        var ad = d.MusteriAdSoyad.Split(' ')[0];
        // Ödeme cümlesini küçük modele seçtirmek yerine hazır veriyoruz; model yalnızca mesajı akıcı yazar.
        var odemeCumlesi = d.KalanTutar > 0
            ? $"Kalan {d.KalanTutar:N0} ₺ ödemeyi sahada yapabilirsiniz."
            : "Ödemeniz tamamdır.";
        var istem = $"""
            Aşağıdaki halı saha rezervasyonu için müşteriye WhatsApp'tan gönderilecek kısa (en fazla 3 cümle),
            samimi ve nazik bir hatırlatma mesajı yaz. Sadece mesaj metnini ver. Yalnızca Türkçe yaz.
            Örnek (yalnızca biçimi taklit et, bilgileri aşağıdakilerle değiştir):
            "Merhaba Ayşe, 5 Mart Çarşamba saat 20:00-21:00 Kapalı Saha 1 rezervasyonunuzu hatırlatmak istedik. [ÖDEME CÜMLESİ] Görüşmek üzere!"
            ([ÖDEME CÜMLESİ] yerine aşağıdaki ödeme cümlesini yaz.)

            Müşteri adı: {ad}
            Saha: {d.SahaAdi}
            Tarih ve saat: {d.Baslangic:dd MMMM yyyy dddd, HH:mm}-{d.Bitis:HH:mm}
            Ödeme cümlesi (mesajda aynen kullan): {odemeCumlesi}
            """;

        _aiMesaj.Enabled = false;
        var eskiMetin = _aiMesaj.Text;
        _aiMesaj.Text = "Yazılıyor...";
        try
        {
            var yanit = await _h.Ai.SohbetEtAsync(
                "Sen bir halı saha işletmesinin müşteri iletişimi asistanısın. Türkçe yaz.",
                new[] { new AiMesaji(AiRol.Kullanici, istem) });
            using var onizleme = new MesajOnizlemeForm("Hatırlatma mesajı (düzenleyebilirsiniz)", yanit);
            onizleme.ShowDialog(this);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(this, ex.Message, "Yapay zeka hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _aiMesaj.Text = eskiMetin;
            _aiMesaj.Enabled = _id is not null;
        }
    }
}
