using DevExpress.XtraEditors;
using HaliSaha.App.Altyapi;

namespace HaliSaha.App.Formlar;

public sealed class AyarlarForm : KayitFormTemeli
{
    private readonly UygulamaAyarlari _ayarlar;
    private readonly TextEdit _adres = new();
    private readonly TextEdit _model = new();

    public AyarlarForm(UygulamaAyarlari ayarlar) : base("Ayarlar — Yapay Zeka (Ollama)", new Size(580, 300))
    {
        _ayarlar = ayarlar;
        _adres.Text = ayarlar.OllamaAdresi;
        _model.Text = ayarlar.Model;

        var not = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            AllowHtmlString = true,
            Width = 500,
            Text = "<color=gray>Yapay zeka, bilgisayarınızda çalışan <b>Ollama</b> ile çalışır: ücretsizdir, API anahtarı gerektirmez " +
                   "ve verileriniz bilgisayardan çıkmaz.<br>Kurulum: ollama.com → ardından komut satırında " +
                   "<b>ollama pull llama3.2</b> komutunu çalıştırın.</color>"
        };

        Alan("Ollama adresi", _adres);
        Alan("Model", _model);
        Duzen.AddItem("", not).TextVisible = false;

        Kural(_adres, v => Uri.TryCreate(v?.ToString(), UriKind.Absolute, out var u) && u.Scheme is "http" or "https"
            ? null
            : "Geçerli bir adres girin (ör. http://localhost:11434).");
        Zorunlu(_model, "Model adı boş bırakılamaz.");
    }

    protected override void Kaydet()
    {
        _ayarlar.OllamaAdresi = _adres.Text.Trim();
        _ayarlar.Model = _model.Text.Trim();
        _ayarlar.Kaydet();
    }
}
