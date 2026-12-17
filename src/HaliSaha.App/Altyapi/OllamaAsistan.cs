using System.Net;
using System.Text;
using System.Text.Json;
using HaliSaha.Core.Interfaces;

namespace HaliSaha.App.Altyapi;

/// <summary>
/// Bilgisayarda çalışan Ollama sunucusunu (varsayılan http://localhost:11434) HttpClient ile çağıran yapay zeka asistanı.
/// Ücretsizdir, API anahtarı gerektirmez ve veriler bilgisayardan dışarı çıkmaz.
/// </summary>
public sealed class OllamaAsistan : IAiAsistan
{
    private readonly HttpClient _http;
    private readonly UygulamaAyarlari _ayarlar;

    public OllamaAsistan(HttpClient http, UygulamaAyarlari ayarlar)
    {
        _http = http;
        _ayarlar = ayarlar;
        _http.Timeout = TimeSpan.FromMinutes(5); // Yerel modeller ilk istekte yüklenirken yavaş olabilir.
    }

    /// <summary>Anahtar gerekmez; sunucunun çalışıp çalışmadığı istek sırasında anlaşılır.</summary>
    public bool Hazir => true;

    public string ModelAdi => string.IsNullOrWhiteSpace(_ayarlar.Model) ? UygulamaAyarlari.VarsayilanModel : _ayarlar.Model;

    private string Adres => (string.IsNullOrWhiteSpace(_ayarlar.OllamaAdresi)
        ? UygulamaAyarlari.VarsayilanOllamaAdresi
        : _ayarlar.OllamaAdresi).TrimEnd('/');

    public async Task<string> SohbetEtAsync(string sistemTalimati, IReadOnlyList<AiMesaji> gecmis,
        CancellationToken iptal = default)
    {
        var mesajlar = new List<object> { new { role = "system", content = sistemTalimati } };
        mesajlar.AddRange(gecmis.Select(m => (object)new
        {
            role = m.Rol == AiRol.Kullanici ? "user" : "assistant",
            content = m.Metin
        }));

        var govde = JsonSerializer.Serialize(new { model = ModelAdi, messages = mesajlar, stream = false });
        using var istek = new HttpRequestMessage(HttpMethod.Post, Adres + "/api/chat")
        {
            Content = new StringContent(govde, Encoding.UTF8, "application/json")
        };

        HttpResponseMessage yanit;
        try
        {
            yanit = await _http.SendAsync(istek, iptal).ConfigureAwait(true);
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException(
                $"Ollama'ya ulaşılamadı ({Adres}). Ollama'nın kurulu ve çalışıyor olduğundan emin olun (ollama.com).");
        }
        catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
        {
            throw new InvalidOperationException("Ollama zamanında yanıt vermedi. Model ilk kez yükleniyor olabilir; biraz sonra tekrar deneyin.");
        }

        using (yanit)
        {
            var metin = await yanit.Content.ReadAsStringAsync(iptal).ConfigureAwait(true);
            if (!yanit.IsSuccessStatusCode)
                throw new InvalidOperationException(HataMesaji(yanit.StatusCode, metin));

            using var belge = JsonDocument.Parse(metin);
            return belge.RootElement.GetProperty("message").GetProperty("content").GetString()?.Trim() ?? "";
        }
    }

    private string HataMesaji(HttpStatusCode kod, string icerik)
    {
        string? api = null;
        try
        {
            using var d = JsonDocument.Parse(icerik);
            api = d.RootElement.GetProperty("error").GetString();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { }

        return kod == HttpStatusCode.NotFound
            ? $"'{ModelAdi}' modeli bulunamadı. Komut satırında şunu çalıştırın:  ollama pull {ModelAdi}"
            : $"Ollama isteği başarısız ({(int)kod}){(api is null ? "" : ": " + api)}";
    }
}
