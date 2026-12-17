using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using HaliSaha.Core.Models;

namespace HaliSaha.App.Raporlar;

/// <summary>
/// DevExpress XtraReport ile kod üzerinden oluşturulan yazdırılabilir rezervasyon listesi (A4 yatay).
/// Başlık, tablo başlığı, veri satırları, genel toplam ve sayfa numarası içerir.
/// </summary>
public sealed class RezervasyonRaporu : XtraReport
{
    private static readonly (string Baslik, string Ifade, float Agirlik, TextAlignment Hiza)[] Kolonlar =
    {
        ("Tarih", "FormatString('{0:dd.MM.yyyy ddd}', [Baslangic])", 1.15f, TextAlignment.MiddleLeft),
        ("Saat", "[SaatAraligi]", 1.0f, TextAlignment.MiddleLeft),
        ("Saha", "[SahaAdi]", 1.4f, TextAlignment.MiddleLeft),
        ("Müşteri", "[MusteriAdSoyad]", 1.8f, TextAlignment.MiddleLeft),
        ("Durum", "[DurumMetni]", 1.0f, TextAlignment.MiddleLeft),
        ("Toplam", "FormatString('{0:N2} ₺', [ToplamTutar])", 1.1f, TextAlignment.MiddleRight),
        ("Ödenen", "FormatString('{0:N2} ₺', [OdenenTutar])", 1.1f, TextAlignment.MiddleRight),
        ("Kalan", "FormatString('{0:N2} ₺', [KalanTutar])", 1.1f, TextAlignment.MiddleRight)
    };

    public RezervasyonRaporu(IReadOnlyList<RezervasyonSatiri> veri, DateTime baslangic, DateTime bitis)
    {
        PaperKind = DXPaperKind.A4;
        Landscape = true;
        Margins = new DXMargins(40, 40, 40, 40);
        Font = new DXFont("Segoe UI", 9.5f);
        DataSource = veri.ToList();
        DisplayName = "Rezervasyon Listesi";

        var genislik = PageWidth - Margins.Left - Margins.Right;

        // ---- Rapor başlığı ----
        var rapBasligi = new ReportHeaderBand { HeightF = 74 };
        rapBasligi.Controls.Add(new XRLabel
        {
            Text = "Halı Saha Otomasyonu — Rezervasyon Listesi",
            Font = new DXFont("Segoe UI Semibold", 17f),
            BoundsF = new RectangleF(0, 0, genislik, 34)
        });
        rapBasligi.Controls.Add(new XRLabel
        {
            Text = $"Dönem: {baslangic:dd.MM.yyyy} – {bitis:dd.MM.yyyy}     •     Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}     •     {veri.Count} rezervasyon",
            ForeColor = Color.DimGray,
            BoundsF = new RectangleF(0, 38, genislik, 22)
        });

        // ---- Sütun başlıkları ----
        var sayfaBasligi = new PageHeaderBand { HeightF = 30 };
        var baslikTablosu = new XRTable { WidthF = genislik, HeightF = 30 };
        var baslikSatiri = new XRTableRow();
        foreach (var k in Kolonlar)
        {
            baslikSatiri.Cells.Add(new XRTableCell
            {
                Text = k.Baslik,
                Weight = k.Agirlik,
                TextAlignment = k.Hiza,
                Font = new DXFont("Segoe UI Semibold", 9.5f),
                BackColor = Color.FromArgb(52, 120, 220),
                ForeColor = Color.White,
                Padding = new PaddingInfo(6, 6, 0, 0)
            });
        }
        baslikTablosu.Rows.Add(baslikSatiri);
        sayfaBasligi.Controls.Add(baslikTablosu);

        // ---- Veri satırları ----
        var detay = new DetailBand { HeightF = 26 };
        var veriTablosu = new XRTable { WidthF = genislik, HeightF = 26 };
        var veriSatiri = new XRTableRow();
        foreach (var k in Kolonlar)
        {
            var hucre = new XRTableCell
            {
                Weight = k.Agirlik,
                TextAlignment = k.Hiza,
                Padding = new PaddingInfo(6, 6, 0, 0),
                Borders = BorderSide.Bottom,
                BorderColor = Color.Gainsboro
            };
            hucre.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", k.Ifade));
            veriSatiri.Cells.Add(hucre);
        }
        veriTablosu.Rows.Add(veriSatiri);
        detay.Controls.Add(veriTablosu);

        // ---- Genel toplam (iptaller dahil değildir: satırlar zaten verilen listeye göre) ----
        var altBilgi = new ReportFooterBand { HeightF = 50 };
        var toplamTablosu = new XRTable { WidthF = genislik, HeightF = 28, LocationF = new PointF(0, 10) };
        var toplamSatiri = new XRTableRow();
        var etiketAgirligi = Kolonlar.Take(5).Sum(k => k.Agirlik);
        toplamSatiri.Cells.Add(new XRTableCell
        {
            Text = "GENEL TOPLAM",
            Weight = etiketAgirligi,
            TextAlignment = TextAlignment.MiddleRight,
            Font = new DXFont("Segoe UI Semibold", 10f),
            Padding = new PaddingInfo(6, 6, 0, 0)
        });
        foreach (var (alan, agirlik) in new[] { ("ToplamTutar", Kolonlar[5].Agirlik), ("OdenenTutar", Kolonlar[6].Agirlik), ("KalanTutar", Kolonlar[7].Agirlik) })
        {
            var hucre = new XRTableCell
            {
                Weight = agirlik,
                TextAlignment = TextAlignment.MiddleRight,
                Font = new DXFont("Segoe UI Semibold", 10f),
                Padding = new PaddingInfo(6, 6, 0, 0),
                Borders = BorderSide.Top,
                BorderColor = Color.Gray
            };
            hucre.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text",
                $"FormatString('{{0:N2}} ₺', sumSum([{alan}]))"));
            toplamSatiri.Cells.Add(hucre);
        }
        toplamTablosu.Rows.Add(toplamSatiri);
        altBilgi.Controls.Add(toplamTablosu);

        // ---- Sayfa numarası ----
        var sayfaAltBilgisi = new PageFooterBand { HeightF = 28 };
        sayfaAltBilgisi.Controls.Add(new XRPageInfo
        {
            PageInfo = PageInfo.NumberOfTotal,
            Format = "Sayfa {0} / {1}",
            TextAlignment = TextAlignment.MiddleRight,
            ForeColor = Color.DimGray,
            BoundsF = new RectangleF(0, 4, genislik, 20)
        });

        Bands.AddRange(new Band[] { rapBasligi, sayfaBasligi, detay, altBilgi, sayfaAltBilgisi });
    }
}
