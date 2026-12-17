using HaliSaha.App.Formlar;
using HaliSaha.Core.Enums;

namespace HaliSaha.App.Altyapi;

/// <summary>
/// Yazılı rapor için ekran görüntüsü alma aracı. Uygulama "--ekran-goruntusu=KLASOR" parametresiyle açılırsa
/// tüm sayfaların ve ana formların görüntüsünü PNG olarak kaydeder, sonra kapanır.
/// </summary>
internal static class EkranGoruntusuAraci
{
    public static async Task CalistirAsync(AnaForm ana, Hizmetler h, IReadOnlyList<string> sayfalar, string klasor)
    {
        Directory.CreateDirectory(klasor);
        await Task.Delay(1500);

        foreach (var sayfa in sayfalar)
        {
            ana.SayfayaGit(sayfa);
            await Task.Delay(2000);
            Kaydet(ana, Path.Combine(klasor, $"sayfa_{sayfa}.png"));
        }

        // Ana formlar: son rezervasyonu ve ilk müşteriyi aç
        var rez = h.Rezervasyonlar.Listele(DateTime.Today, DateTime.Today.AddDays(7))
            .FirstOrDefault(r => r.Durum != RezervasyonDurumu.Iptal);
        if (rez != null)
        {
            using var form = new RezervasyonForm(h, rez.Id);
            await GosterVeKaydet(form, ana, Path.Combine(klasor, "form_rezervasyon_duzenle.png"));
        }
        using (var yeni = new RezervasyonForm(h))
            await GosterVeKaydet(yeni, ana, Path.Combine(klasor, "form_rezervasyon_yeni.png"));

        var musteri = h.Musteriler.Listele().FirstOrDefault();
        if (musteri != null)
        {
            using var form = new MusteriForm(h.Musteriler, h.Musteriler.Getir(musteri.Id));
            await GosterVeKaydet(form, ana, Path.Combine(klasor, "form_musteri.png"));
        }

        Application.Exit();
    }

    private static async Task GosterVeKaydet(Form form, Form sahip, string yol)
    {
        form.Owner = sahip;
        form.StartPosition = FormStartPosition.CenterParent;
        form.Show();
        await Task.Delay(1500);
        Kaydet(form, yol);
        form.Close();
    }

    private static void Kaydet(Form form, string yol)
    {
        using var bmp = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
        bmp.Save(yol, System.Drawing.Imaging.ImageFormat.Png);
    }
}
