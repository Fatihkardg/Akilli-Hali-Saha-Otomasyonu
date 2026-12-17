using System.Text.Json;

namespace HaliSaha.App.Altyapi;

/// <summary>
/// Kullanıcıya özel ayarlar. Dosya uygulama klasöründe "ayarlar.json" olarak tutulur ve .gitignore ile
/// repoya yüklenmez. Parola/anahtar saklanmaz; yapay zeka yerel Ollama ile çalışır.
/// </summary>
public sealed class UygulamaAyarlari
{
    public const string VarsayilanModel = "llama3.2";
    public const string VarsayilanOllamaAdresi = "http://localhost:11434";

    public string OllamaAdresi { get; set; } = VarsayilanOllamaAdresi;
    public string Model { get; set; } = VarsayilanModel;
    public string Tema { get; set; } = "WXI";

    private static string DosyaYolu => Path.Combine(AppContext.BaseDirectory, "ayarlar.json");

    public static UygulamaAyarlari Yukle()
    {
        try
        {
            if (File.Exists(DosyaYolu))
                return JsonSerializer.Deserialize<UygulamaAyarlari>(File.ReadAllText(DosyaYolu)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Bozuk ayar dosyası uygulamanın açılmasını engellememeli; varsayılanlarla devam edilir.
        }
        return new UygulamaAyarlari();
    }

    public void Kaydet()
    {
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(DosyaYolu, json);
    }
}
