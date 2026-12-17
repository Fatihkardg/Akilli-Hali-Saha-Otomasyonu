namespace HaliSaha.Core.Exceptions;

/// <summary>Uygulamaya özgü tüm hataların ortak atası. Arayüz bu tipi yakalayıp kullanıcıya anlamlı mesaj gösterir.</summary>
public abstract class HaliSahaException : Exception
{
    protected HaliSahaException(string mesaj) : base(mesaj) { }
}

/// <summary>Girdi doğrulama hatası (boş alan, hatalı format, geçersiz aralık vb.).</summary>
public class DogrulamaException : HaliSahaException
{
    public DogrulamaException(string mesaj) : base(mesaj) { }
}

/// <summary>İş kuralı ihlali (ör. ödemesi olan rezervasyon silinemez).</summary>
public class IsKuraliException : HaliSahaException
{
    public IsKuraliException(string mesaj) : base(mesaj) { }
}

/// <summary>Aynı sahada çakışan bir rezervasyon varsa fırlatılır.</summary>
public class RezervasyonCakismaException : HaliSahaException
{
    public DateTime CakisanBaslangic { get; }
    public DateTime CakisanBitis { get; }

    public RezervasyonCakismaException(string sahaAdi, DateTime baslangic, DateTime bitis)
        : base($"{sahaAdi} sahası {baslangic:dd.MM.yyyy HH:mm}-{bitis:HH:mm} saatleri arasında zaten rezerve.")
    {
        CakisanBaslangic = baslangic;
        CakisanBitis = bitis;
    }
}

public class StokYetersizException : HaliSahaException
{
    public StokYetersizException(string urunAdi, int mevcut, int istenen)
        : base($"'{urunAdi}' için yeterli stok yok (mevcut: {mevcut}, istenen: {istenen}).") { }
}

public class KayitBulunamadiException : HaliSahaException
{
    public KayitBulunamadiException(string tur, int id) : base($"{tur} kaydı bulunamadı (Id: {id}).") { }
}
