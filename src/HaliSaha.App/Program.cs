using System.Globalization;
using System.Net.Http;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using HaliSaha.App.Altyapi;
using HaliSaha.Core.Interfaces;
using HaliSaha.Core.Pricing;
using HaliSaha.Core.Services;
using HaliSaha.Data;
using Microsoft.Extensions.DependencyInjection;

namespace HaliSaha.App;

internal static class Program
{
    /// <summary>
    /// Komut satırı (isteğe bağlı): --sayfa=takvim  ve  --db=C:\yol\halisaha.db
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        var kultur = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = kultur;
        CultureInfo.DefaultThreadCurrentUICulture = kultur;
        Thread.CurrentThread.CurrentCulture = kultur;
        Thread.CurrentThread.CurrentUICulture = kultur;

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => BeklenmeyenHata(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => BeklenmeyenHata(e.ExceptionObject as Exception);

        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.75f);
        TurkceYerellestirme.Uygula();

        var ayarlar = UygulamaAyarlari.Yukle();
        try { UserLookAndFeel.Default.SetSkinStyle(ayarlar.Tema); }
        catch (Exception) { UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI); }

        var dbYolu = Arguman(args, "--db") ?? Path.Combine(AppContext.BaseDirectory, "halisaha.db");
        var servisler = ServisleriKur(ayarlar, dbYolu);

        try
        {
            VeritabaniBaslatici.Baslat(servisler.GetRequiredService<EfUnitOfWorkFactory>());
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Veritabanı başlatılamadı:\n" + ex.Message + $"\n\nDosya: {dbYolu}", "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var hizmetler = servisler.GetRequiredService<Hizmetler>();
        var anaForm = new AnaForm(hizmetler, Arguman(args, "--sayfa"));

        // Rapor için ekran görüntüsü modu: tüm sayfaları PNG olarak kaydedip kapanır.
        if (Arguman(args, "--ekran-goruntusu") is { Length: > 0 } klasor)
            anaForm.Shown += async (_, _) => await EkranGoruntusuAraci.CalistirAsync(anaForm, hizmetler, anaForm.SayfaAnahtarlari, klasor);

        Application.Run(anaForm);
    }

    private static ServiceProvider ServisleriKur(UygulamaAyarlari ayarlar, string dbYolu) =>
        new ServiceCollection()
            .AddSingleton(ayarlar)
            .AddSingleton(TimeProvider.System)
            .AddSingleton(_ => EfUnitOfWorkFactory.SqliteIle(dbYolu))
            .AddSingleton<IUnitOfWorkFactory>(sp => sp.GetRequiredService<EfUnitOfWorkFactory>())
            .AddSingleton<IFiyatHesaplayici>(_ => FiyatHesaplayici.Varsayilan())
            .AddSingleton<MusteriServisi>()
            .AddSingleton<SahaServisi>()
            .AddSingleton<UrunServisi>()
            .AddSingleton<RezervasyonServisi>()
            .AddSingleton<RaporServisi>()
            .AddSingleton<AiBaglamOlusturucu>()
            .AddSingleton<HttpClient>()
            .AddSingleton<IAiAsistan, OllamaAsistan>()
            .AddSingleton<Hizmetler>()
            .BuildServiceProvider();

    private static string? Arguman(string[] args, string ad)
    {
        var onek = ad + "=";
        return args.FirstOrDefault(a => a.StartsWith(onek, StringComparison.OrdinalIgnoreCase))?[onek.Length..];
    }

    private static void BeklenmeyenHata(Exception? ex)
    {
        XtraMessageBox.Show("Beklenmeyen bir hata oluştu. Uygulama açık kalmaya devam edecek.\n\n" + ex?.Message,
            "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
