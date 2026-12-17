using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using HaliSaha.App.Altyapi;
using HaliSaha.App.Formlar;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Gorunumler;

/// <summary>Günlük özet: KPI kartları, son 14 günün tahsilatı, saha doluluğu ve bugünün programı.</summary>
public sealed class DashboardView : XtraUserControl, IGorunum
{
    private readonly Hizmetler _h;
    private readonly KpiKarti _bugunRez = new("Bugünkü rezervasyon", Color.FromArgb(52, 120, 220));
    private readonly KpiKarti _bugunTahsilat = new("Bugünkü tahsilat", Color.FromArgb(46, 160, 100));
    private readonly KpiKarti _ayTahsilat = new("Bu ay tahsilat", Color.FromArgb(120, 90, 200));
    private readonly KpiKarti _alacak = new("Bekleyen alacak", Color.FromArgb(220, 120, 40));
    private readonly ChartControl _gelirGrafik = GrafikYardimcisi.YeniGrafik();
    private readonly ChartControl _dolulukGrafik = GrafikYardimcisi.YeniGrafik();
    private readonly GridControl _program = GridYardimcisi.OlusturGrid(aramaPaneli: false);
    private readonly GroupControl _programGrubu = new() { Dock = DockStyle.Fill };

    public string Baslik => "Panel";

    public DashboardView(Hizmetler h)
    {
        _h = h;
        Dock = DockStyle.Fill;

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 3,
            Padding = new Padding(10)
        };
        for (var i = 0; i < 4; i++) tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        foreach (var (kart, kolon) in new[] { (_bugunRez, 0), (_bugunTahsilat, 1), (_ayTahsilat, 2), (_alacak, 3) })
        {
            kart.Dock = DockStyle.Fill;
            kart.Margin = new Padding(0, 0, 8, 8);
            tablo.Controls.Add(kart, kolon, 0);
        }

        var gelirGrubu = new GroupControl { Text = "Son 14 gün tahsilat", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 8) };
        gelirGrubu.Controls.Add(_gelirGrafik);
        tablo.Controls.Add(gelirGrubu, 0, 1);
        tablo.SetColumnSpan(gelirGrubu, 2);

        var dolulukGrubu = new GroupControl { Text = "Saha doluluğu (son 30 gün)", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        dolulukGrubu.Controls.Add(_dolulukGrafik);
        tablo.Controls.Add(dolulukGrubu, 2, 1);
        tablo.SetColumnSpan(dolulukGrubu, 2);

        _programGrubu.Margin = new Padding(0);
        _programGrubu.Controls.Add(_program);
        tablo.Controls.Add(_programGrubu, 0, 2);
        tablo.SetColumnSpan(_programGrubu, 4);

        Controls.Add(tablo);

        var v = _program.Gorunum();
        RezervasyonKolonlari.Ekle(v, tarihGoster: false);
        GridYardimcisi.DurumRenkleriniUygula(v);
        v.DoubleClick += (_, _) =>
        {
            if (v.CalcHitInfo(_program.PointToClient(MousePosition)).InRow && v.GetFocusedRow() is RezervasyonSatiri r)
            {
                using var form = new RezervasyonForm(_h, r.Id);
                form.ShowDialog(FindForm());
                if (form.Degisti) Yenile();
            }
        };
    }

    public void Yenile()
    {
        UiYardimcilari.Calistir(this, () =>
        {
            var bugun = DateTime.Today;
            var ozet = _h.Raporlar.Ozet();

            _bugunRez.Doldur(ozet.BugunRezervasyon.ToString(), $"{ozet.BugunKalanRezervasyon} tanesi henüz oynanmadı");
            _bugunTahsilat.Doldur($"{ozet.BugunTahsilat:N0} ₺", "bugün alınan ödemeler");
            _ayTahsilat.Doldur($"{ozet.AyTahsilat:N0} ₺", $"{bugun:MMMM yyyy}");
            _alacak.Doldur($"{ozet.BekleyenAlacak:N0} ₺",
                ozet.DusukStokUrun > 0 ? $"⚠ {ozet.DusukStokUrun} ürünün stoğu kritik" : "tahsil edilecek tutar");

            GrafikYardimcisi.GelirDoldur(_gelirGrafik, _h.Raporlar.GelirSerisi(bugun.AddDays(-13), bugun));
            GrafikYardimcisi.DolulukDoldur(_dolulukGrafik, _h.Raporlar.SahaDoluluk(bugun.AddDays(-29), bugun));

            var program = _h.Rezervasyonlar.Listele(bugun, bugun.AddDays(1))
                .Where(r => r.Durum != RezervasyonDurumu.Iptal)
                .ToList();
            _program.DataSource = program;
            _programGrubu.Text = $"Bugünün programı — {UiYardimcilari.Gun(bugun)} ({program.Count} rezervasyon)";
        });
    }

    /// <summary>Başlık, büyük değer ve alt açıklama içeren renkli şeritli özet kartı.</summary>
    private sealed class KpiKarti : PanelControl
    {
        private readonly LabelControl _baslik = new() { AutoSizeMode = LabelAutoSizeMode.None };
        private readonly LabelControl _deger = new() { AutoSizeMode = LabelAutoSizeMode.None };
        private readonly LabelControl _alt = new() { AutoSizeMode = LabelAutoSizeMode.None };

        public KpiKarti(string baslik, Color vurgu)
        {
            Padding = new Padding(16, 6, 6, 6);
            var serit = new PanelControl { Dock = DockStyle.Left, Width = 6, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
            serit.Appearance.BackColor = vurgu;
            serit.Appearance.Options.UseBackColor = true;

            _baslik.Text = baslik;
            _baslik.Appearance.ForeColor = Color.Gray;
            _baslik.Appearance.Font = new Font("Segoe UI", 9.5f);
            _baslik.Dock = DockStyle.Top;
            _baslik.Height = 24;

            _deger.Appearance.Font = new Font("Segoe UI Semibold", 22f);
            _deger.Appearance.ForeColor = vurgu;
            _deger.Dock = DockStyle.Top;
            _deger.Height = 42;

            _alt.Appearance.ForeColor = Color.Gray;
            _alt.Dock = DockStyle.Fill;

            Controls.Add(_alt);
            Controls.Add(_deger);
            Controls.Add(_baslik);
            Controls.Add(serit);
        }

        public void Doldur(string deger, string alt)
        {
            _deger.Text = deger;
            _alt.Text = alt;
        }
    }
}
