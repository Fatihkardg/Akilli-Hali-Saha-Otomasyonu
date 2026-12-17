namespace HaliSaha.Core.Interfaces;

public enum AiRol { Kullanici, Asistan }

public sealed record AiMesaji(AiRol Rol, string Metin);

/// <summary>Yapay zeka sohbet asistanı sözleşmesi. Farklı sağlayıcılar (yerel Ollama vb.) bu arayüzü uygulayabilir.</summary>
public interface IAiAsistan
{
    /// <summary>Asistan kullanıma hazır mı?</summary>
    bool Hazir { get; }

    string ModelAdi { get; }

    Task<string> SohbetEtAsync(
        string sistemTalimati,
        IReadOnlyList<AiMesaji> gecmis,
        CancellationToken iptal = default);
}
