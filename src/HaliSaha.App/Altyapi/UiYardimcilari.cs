using System.Globalization;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using HaliSaha.Core.Exceptions;

namespace HaliSaha.App.Altyapi;

public static class UiYardimcilari
{
    public static readonly CultureInfo Kultur = new("tr-TR");
    public const string ParaBicimi = "#,##0.00 ₺";
    public const string ParaBicimiKisa = "#,##0 ₺";

    /// <summary>
    /// Bir işlemi çalıştırır. Beklenen uygulama hatalarını (doğrulama, çakışma, iş kuralı) kullanıcıya
    /// uyarı olarak, beklenmeyenleri hata olarak gösterir. Başarılıysa true döner.
    /// </summary>
    public static bool Calistir(IWin32Window? sahip, Action islem)
    {
        try
        {
            islem();
            return true;
        }
        catch (RezervasyonCakismaException ex)
        {
            XtraMessageBox.Show(sahip, ex.Message + "\n\nLütfen farklı bir saat veya saha seçin.",
                "Saat dolu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (HaliSahaException ex)
        {
            XtraMessageBox.Show(sahip, ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(sahip, "Beklenmeyen bir hata oluştu:\n" + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        return false;
    }

    public static bool Onay(IWin32Window? sahip, string soru, string baslik = "Onay") =>
        XtraMessageBox.Show(sahip, soru, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    public static void Bilgi(IWin32Window? sahip, string mesaj, string baslik = "Bilgi") =>
        XtraMessageBox.Show(sahip, mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);

    /// <summary>DevExpress.Images paketindeki SVG simgesini adıyla getirir (ör. "business objects/bo_customer").</summary>
    public static SvgImage? Simge(string ad)
    {
        try
        {
            return DevExpress.Images.ImageResourceCache.Default.GetSvgImage("svgimages/" + ad.Replace(" ", "%20") + ".svg");
        }
        catch
        {
            return null;
        }
    }

    public static string Gun(DateTime t) => t.ToString("dd MMMM yyyy, dddd", Kultur);
}
