using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraScheduler;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Formlar;
using HaliSaha.Core;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Gorunumler;

/// <summary>
/// Rezervasyon takvimi: her saha bir sütun/satır olarak gösterilir. Boş hücreye çift tıklayarak yeni rezervasyon açılır,
/// bir rezervasyon sürüklenerek saat veya saha değiştirilir (çakışma kontrolü servis katmanında yapılır).
/// </summary>
public sealed class TakvimView : XtraUserControl, IGorunum
{
    private const int EtiketBeklemede = 0, EtiketOnayli = 1, EtiketTamamlandi = 2;

    private readonly Hizmetler _h;
    private readonly SchedulerControl _takvim = new() { Dock = DockStyle.Fill };
    private readonly SchedulerDataStorage _depo = new();
    private readonly DateNavigator _tarihSecici = new() { Dock = DockStyle.Top, Height = 240 };
    private readonly LabelControl _baslik = new() { Margin = new Padding(14, 8, 0, 0) };
    private readonly List<TakvimKaydi> _kayitlar = new();
    private readonly List<SahaKaynagi> _kaynaklar = new();
    private DateTime _yuklenenBas = DateTime.MaxValue;
    private DateTime _yuklenenBit = DateTime.MinValue;
    private bool _yukleniyor;

    public string Baslik => "Takvim";

    public TakvimView(Hizmetler h)
    {
        _h = h;
        Dock = DockStyle.Fill;

        // ---- Sol panel: tarih seçici + gösterge ----
        var sol = new PanelControl { Dock = DockStyle.Left, Width = 290, Padding = new Padding(6) };
        _tarihSecici.SchedulerControl = _takvim;
        _tarihSecici.ShowTodayButton = true;

        var gosterge = new GroupControl { Text = "Durum renkleri", Dock = DockStyle.Top, Height = 124 };
        var renkSatirlari = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(8, 4, 0, 0) };
        renkSatirlari.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 26));
        renkSatirlari.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var (renk, ad) in new[]
                 {
                     (Color.FromArgb(255, 214, 102), "Beklemede"),
                     (Color.FromArgb(120, 200, 140), "Onaylandı"),
                     (Color.FromArgb(160, 190, 230), "Tamamlandı")
                 })
        {
            var kutu = new LabelControl { Text = "", AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(16, 16), Margin = new Padding(0, 4, 0, 4) };
            kutu.Appearance.BackColor = renk;
            kutu.Appearance.Options.UseBackColor = true;
            renkSatirlari.Controls.Add(kutu);
            renkSatirlari.Controls.Add(new LabelControl { Text = ad, Margin = new Padding(0, 4, 0, 4) });
        }
        gosterge.Controls.Add(renkSatirlari);

        var ipucu = new LabelControl
        {
            Text = "• Boş hücreye çift tıklayın: yeni rezervasyon\n• Rezervasyonu sürükleyin: saat/saha değiştir\n• Sağ tık: durum işlemleri",
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Padding = new Padding(4, 10, 4, 4)
        };
        ipucu.Appearance.ForeColor = Color.Gray;
        sol.Controls.Add(ipucu);
        sol.Controls.Add(gosterge);
        sol.Controls.Add(_tarihSecici);

        // ---- Üst araç çubuğu ----
        var arac = new AracCubugu();
        arac.Dugme("Yeni rezervasyon", "outlook inspired/new", YeniRezervasyon);
        arac.Dugme("", "arrows/prev", () => Kaydir(-1), "Önceki").MinimumSize = new Size(40, 36);
        arac.Dugme("Bugün", "outlook inspired/today", () => _takvim.GoToToday());
        arac.Dugme("", "arrows/next", () => Kaydir(1), "Sonraki").MinimumSize = new Size(40, 36);
        arac.Dugme("Gün", "scheduling/dayview", () => GorunumSec(SchedulerViewType.Day));
        arac.Dugme("Hafta", "scheduling/fullweekview", () => GorunumSec(SchedulerViewType.FullWeek));
        arac.Dugme("Zaman çizelgesi", "scheduling/timelineview", () => GorunumSec(SchedulerViewType.Timeline));
        _baslik.Appearance.Font = new Font("Segoe UI Semibold", 12f);
        arac.Controls.Add(_baslik);

        Controls.Add(_takvim);
        Controls.Add(arac);
        Controls.Add(sol);

        TakvimiAyarla();
    }

    // ------------------------------------------------------------------ kurulum

    private void TakvimiAyarla()
    {
        _takvim.DataStorage = _depo;

        var m = _depo.Appointments.Mappings;
        m.AppointmentId = nameof(TakvimKaydi.Id);
        m.Start = nameof(TakvimKaydi.Baslangic);
        m.End = nameof(TakvimKaydi.Bitis);
        m.Subject = nameof(TakvimKaydi.Konu);
        m.Location = nameof(TakvimKaydi.Konum);
        m.Description = nameof(TakvimKaydi.Aciklama);
        m.ResourceId = nameof(TakvimKaydi.SahaId);
        m.Label = nameof(TakvimKaydi.Etiket);
        _depo.Resources.Mappings.Id = nameof(SahaKaynagi.Id);
        _depo.Resources.Mappings.Caption = nameof(SahaKaynagi.Ad);
        _depo.Resources.Mappings.Color = nameof(SahaKaynagi.Renk);
        _depo.Appointments.DataSource = _kayitlar;
        _depo.Resources.DataSource = _kaynaklar;

        var etiketler = _depo.Appointments.Labels;
        etiketler.Clear();
        etiketler.Add(etiketler.CreateNewLabel(EtiketBeklemede, "Beklemede", "Beklemede", Color.FromArgb(255, 214, 102)));
        etiketler.Add(etiketler.CreateNewLabel(EtiketOnayli, "Onaylandı", "Onaylandı", Color.FromArgb(120, 200, 140)));
        etiketler.Add(etiketler.CreateNewLabel(EtiketTamamlandi, "Tamamlandı", "Tamamlandı", Color.FromArgb(160, 190, 230)));

        _takvim.GroupType = SchedulerGroupType.Resource;
        _takvim.ActiveViewType = SchedulerViewType.Day;
        _takvim.Start = DateTime.Today;

        var gun = _takvim.DayView;
        gun.ShowAllDayArea = false;
        gun.TimeScale = TimeSpan.FromMinutes(30);
        gun.ShowWorkTimeOnly = true;
        gun.WorkTime.Start = TimeSpan.FromHours(IsletmeSaatleri.AcilisSaati);
        gun.WorkTime.End = TimeSpan.FromHours(IsletmeSaatleri.KapanisSaati);
        gun.VisibleTime.Start = TimeSpan.FromHours(IsletmeSaatleri.AcilisSaati);
        gun.VisibleTime.End = TimeSpan.FromHours(IsletmeSaatleri.KapanisSaati);
        gun.AppointmentDisplayOptions.ShowRecurrence = false;

        var opt = _takvim.OptionsCustomization;
        opt.AllowInplaceEditor = UsedAppointmentType.None;
        opt.AllowAppointmentResize = UsedAppointmentType.None;
        opt.AllowAppointmentCopy = UsedAppointmentType.None;
        opt.AllowAppointmentDelete = UsedAppointmentType.None;
        opt.AllowAppointmentMultiSelect = false;
        opt.AllowAppointmentConflicts = AppointmentConflictsMode.Forbidden;

        _takvim.EditAppointmentFormShowing += (_, e) =>
        {
            e.Handled = true; // DevExpress'in varsayılan düzenleme formu yerine kendi formumuz açılır.
            if (e.Appointment.Id is int id) RezervasyonAc(id);
            else RezervasyonAc(null, e.Appointment.Start, e.Appointment.ResourceId as int?);
        };
        _takvim.AppointmentDrop += TakvimdeSurukle;
        _takvim.PopupMenuShowing += MenuOzellestir;
        _takvim.VisibleIntervalChanged += (_, _) =>
        {
            BaslikGuncelle();
            if (!_yukleniyor) AralikGerekirseYukle();
        };
    }

    // ------------------------------------------------------------------ veri

    public void Yenile()
    {
        _yuklenenBas = DateTime.MaxValue;
        _yuklenenBit = DateTime.MinValue;

        UiYardimcilari.Calistir(this, () =>
        {
            _kaynaklar.Clear();
            _kaynaklar.AddRange(_h.Sahalar.Listele().Where(s => s.Aktif).OrderBy(s => s.Ad)
                .Select(s => new SahaKaynagi { Id = s.Id, Ad = $"{s.Ad} ({s.Tur}, {s.KapasiteMetni})" }));
            _depo.Resources.DataSource = null;
            _depo.Resources.DataSource = _kaynaklar;
        });
        AralikGerekirseYukle(zorla: true);
        BaslikGuncelle();
    }

    private void AralikGerekirseYukle(bool zorla = false)
    {
        var gorunen = _takvim.ActiveView.GetVisibleIntervals();
        if (gorunen.Count == 0) return;
        var bas = gorunen.Start.Date;
        var bit = gorunen.End.Date.AddDays(1);
        if (!zorla && bas >= _yuklenenBas && bit <= _yuklenenBit) return;

        // Görünen aralığın iki yanına 30 gün pay bırakılır; böylece gezinirken sürekli sorgu atılmaz.
        var yeniBas = bas.AddDays(-30);
        var yeniBit = bit.AddDays(30);

        _yukleniyor = true;
        _takvim.BeginUpdate();
        try
        {
            UiYardimcilari.Calistir(this, () =>
            {
                var satirlar = _h.Rezervasyonlar.Listele(yeniBas, yeniBit)
                    .Where(r => r.Durum != RezervasyonDurumu.Iptal)
                    .Select(TakvimKaydi.Olustur)
                    .ToList();
                _kayitlar.Clear();
                _kayitlar.AddRange(satirlar);
                _yuklenenBas = yeniBas;
                _yuklenenBit = yeniBit;
            });
            _depo.Appointments.DataSource = null;
            _depo.Appointments.DataSource = _kayitlar;
        }
        finally
        {
            _takvim.EndUpdate();
            _yukleniyor = false;
        }
    }

    private void BaslikGuncelle()
    {
        var gorunen = _takvim.ActiveView.GetVisibleIntervals();
        if (gorunen.Count == 0) return;
        var bas = gorunen.Start.Date;
        var son = gorunen.End.AddSeconds(-1).Date;
        _baslik.Text = bas == son
            ? UiYardimcilari.Gun(bas)
            : $"{bas:dd MMMM} – {son:dd MMMM yyyy}";
    }

    // ------------------------------------------------------------------ gezinme

    private void GorunumSec(SchedulerViewType tip)
    {
        _takvim.ActiveViewType = tip;
        _takvim.GroupType = SchedulerGroupType.Resource;
    }

    private void Kaydir(int yon)
    {
        var adim = _takvim.ActiveViewType == SchedulerViewType.FullWeek ? 7 : 1;
        _takvim.Start = _takvim.Start.AddDays(adim * yon);
    }

    // ------------------------------------------------------------------ rezervasyon işlemleri

    private void YeniRezervasyon()
    {
        var secim = _takvim.SelectedInterval;
        var kaynak = _takvim.SelectedResource?.Id as int?;
        RezervasyonAc(null, secim?.Start ?? DateTime.Now, kaynak);
    }

    private void RezervasyonAc(int? id, DateTime? baslangic = null, int? sahaId = null)
    {
        using var form = new RezervasyonForm(_h, id, baslangic, sahaId);
        form.ShowDialog(FindForm());
        if (form.Degisti) Yenile();
    }

    private void TakvimdeSurukle(object? sender, AppointmentDragEventArgs e)
    {
        // Sürükle-bırak: değişikliği servise yazarız; çakışma veya kural ihlalinde bırakma geri alınır.
        var apt = e.EditedAppointment;
        if (apt.Id is not int id) return;

        var yeniSaha = apt.ResourceId as int? ?? e.SourceAppointment.ResourceId as int?;
        var bas = apt.Start;
        var bit = apt.End;
        e.Allow = false; // Görsel güncellemeyi biz yaparız (veritabanından yeniden yükleyerek).

        if (yeniSaha is int sahaId)
        {
            UiYardimcilari.Calistir(FindForm(), () => _h.Rezervasyonlar.Tasi(id, sahaId, bas, bit));
        }
        BeginInvoke(new Action(Yenile));
    }

    private void MenuOzellestir(object? sender, PopupMenuShowingEventArgs e)
    {
        if (e.Menu is null) return;

        if (e.Menu.Id == SchedulerMenuItemId.AppointmentMenu)
        {
            var secili = _takvim.SelectedAppointments.FirstOrDefault();
            if (secili?.Id is not int id) return;
            e.Menu.Items.Clear();
            e.Menu.Items.Add(new DXMenuItem("Düzenle...", (_, _) => RezervasyonAc(id)));
            e.Menu.Items.Add(new DXMenuItem("Onayla", (_, _) => DurumDegistir(id, RezervasyonDurumu.Onaylandi)) { BeginGroup = true });
            e.Menu.Items.Add(new DXMenuItem("Tamamlandı olarak işaretle", (_, _) => DurumDegistir(id, RezervasyonDurumu.Tamamlandi)));
            e.Menu.Items.Add(new DXMenuItem("Beklemeye al", (_, _) => DurumDegistir(id, RezervasyonDurumu.Beklemede)));
            e.Menu.Items.Add(new DXMenuItem("İptal et", (_, _) =>
            {
                if (UiYardimcilari.Onay(FindForm(), "Bu rezervasyon iptal edilsin mi?"))
                    DurumDegistir(id, RezervasyonDurumu.Iptal);
            }) { BeginGroup = true });
        }
        else if (e.Menu.Id == SchedulerMenuItemId.DefaultMenu)
        {
            e.Menu.Items.Clear();
            e.Menu.Items.Add(new DXMenuItem("Yeni rezervasyon...", (_, _) => YeniRezervasyon()));
            e.Menu.Items.Add(new DXMenuItem("Bugüne git", (_, _) => _takvim.GoToToday()) { BeginGroup = true });
        }
    }

    private void DurumDegistir(int id, RezervasyonDurumu durum)
    {
        if (UiYardimcilari.Calistir(FindForm(), () => _h.Rezervasyonlar.DurumDegistir(id, durum)))
            Yenile();
    }

    // ------------------------------------------------------------------ takvim veri sınıfları

    /// <summary>SchedulerControl'e bağlanan, yalnızca gösterim için düzleştirilmiş randevu.</summary>
    public sealed class TakvimKaydi
    {
        public int Id { get; set; }
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public string Konu { get; set; } = "";
        public string Konum { get; set; } = "";
        public string? Aciklama { get; set; }
        public int SahaId { get; set; }
        public int Etiket { get; set; }

        public static TakvimKaydi Olustur(RezervasyonSatiri r) => new()
        {
            Id = r.Id,
            Baslangic = r.Baslangic,
            Bitis = r.Bitis,
            Konu = r.MusteriAdSoyad,
            Konum = r.KalanTutar > 0
                ? $"{r.ToplamTutar:N0} ₺ • kalan {r.KalanTutar:N0} ₺"
                : $"{r.ToplamTutar:N0} ₺ • ödendi",
            Aciklama = r.Notlar,
            SahaId = r.SahaId,
            Etiket = r.Durum switch
            {
                RezervasyonDurumu.Beklemede => EtiketBeklemede,
                RezervasyonDurumu.Tamamlandi => EtiketTamamlandi,
                _ => EtiketOnayli
            }
        };
    }

    public sealed class SahaKaynagi
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        /// <summary>Saha sütun başlığı rengi; durum renkleriyle karışmaması için nötr gri.</summary>
        public Color Renk { get; set; } = Color.FromArgb(225, 228, 232);
    }
}
