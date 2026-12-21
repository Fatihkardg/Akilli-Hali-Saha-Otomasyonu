using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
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

    // Küçük yerel modeller Türkçe yazarken sık sık İngilizce kelime karıştırır; kural her isteğe eklenir.
    private const string TurkceKurali = """


        DİL KURALI (çok önemli): Yanıtın tamamı yalnızca Türkçe olsun. Tek bir İngilizce kelime bile kullanma
        (örneğin "scheduled", "reserved", "will be", "yesterday", "tomorrow" yazma).
        Tarih ve saatleri Türkçe yaz (örnek: "21 Aralık Pazartesi saat 12:00-13:00").
        Kendinden bilgi ekleme; yalnızca verilen bilgileri kullan.
        """;

    /// <summary>Anahtar gerekmez; sunucunun çalışıp çalışmadığı istek sırasında anlaşılır.</summary>
    public bool Hazir => true;

    public string ModelAdi => string.IsNullOrWhiteSpace(_ayarlar.Model) ? UygulamaAyarlari.VarsayilanModel : _ayarlar.Model;

    private string Adres => (string.IsNullOrWhiteSpace(_ayarlar.OllamaAdresi)
        ? UygulamaAyarlari.VarsayilanOllamaAdresi
        : _ayarlar.OllamaAdresi).TrimEnd('/');

    // Küçük modelin yanıtta kaçırdığı bariz İngilizce sözcükler (Türkçede karşılığı olmayan, karışması imkânsız kelimeler).
    private static readonly Regex IngilizceKelime = new(
        @"\b(scheduled|reserved|will|willer|yesterday|tomorrow|today|your|the|and|with|for|you|please|reminder|payment|booking|appointment|have|has|been|this|that|thank|thanks|hello|dear)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private const int EnFazlaTekrar = 2;

    public async Task<string> SohbetEtAsync(string sistemTalimati, IReadOnlyList<AiMesaji> gecmis,
        CancellationToken iptal = default)
    {
        var yanit = await TekYanitAsync(sistemTalimati, gecmis, iptal).ConfigureAwait(true);

        // Yanıtta İngilizce kelime kaldıysa modelden aynı metni yalnızca Türkçe yeniden yazması istenir.
        for (var deneme = 0; deneme < EnFazlaTekrar && IngilizceKelime.IsMatch(yanit); deneme++)
        {
            var duzeltme = new List<AiMesaji>(gecmis)
            {
                new(AiRol.Asistan, yanit),
                new(AiRol.Kullanici, "Yanıtında İngilizce kelime var. Aynı mesajı hiçbir İngilizce kelime kullanmadan, " +
                                     "yalnızca Türkçe olarak yeniden yaz. Sadece mesaj metnini ver.")
            };
            yanit = await TekYanitAsync(sistemTalimati, duzeltme, iptal).ConfigureAwait(true);
        }

        return yanit;
    }

    private async Task<string> TekYanitAsync(string sistemTalimati, IReadOnlyList<AiMesaji> gecmis,
        CancellationToken iptal)
    {
        var mesajlar = new List<object> { new { role = "system", content = sistemTalimati + TurkceKurali } };
        mesajlar.AddRange(gecmis.Select(m => (object)new
        {
            role = m.Rol == AiRol.Kullanici ? "user" : "assistant",
            content = m.Metin
        }));

        // Düşük sıcaklık: küçük modellerin yanıtın ortasında İngilizceye kaymasını azaltır.
        var govde = JsonSerializer.Serialize(new
        {
            model = ModelAdi,
            messages = mesajlar,
            stream = false,
            options = new { temperature = 0.2, top_p = 0.8 }
        });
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
