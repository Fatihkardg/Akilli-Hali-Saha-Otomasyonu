using HaliSaha.Core.Enums;

namespace HaliSaha.Core.Entities;

public class Rezervasyon : BaseEntity
{
    public int SahaId { get; set; }
    public Saha? Saha { get; set; }

    public int MusteriId { get; set; }
    public Musteri? Musteri { get; set; }

    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public RezervasyonDurumu Durum { get; set; } = RezervasyonDurumu.Beklemede;

    /// <summary>Fiyat kurallarıyla hesaplanıp kaydedilen saha kiralama ücreti.</summary>
    public decimal SahaUcreti { get; set; }

    public string? Notlar { get; set; }

    public ICollection<RezervasyonKalemi> Kalemler { get; set; } = new List<RezervasyonKalemi>();
    public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();

    public double SureSaat => (Bitis - Baslangic).TotalHours;
    public decimal UrunTutari => Kalemler.Sum(k => k.Tutar);
    public decimal ToplamTutar => SahaUcreti + UrunTutari;
    public decimal OdenenTutar => Odemeler.Sum(o => o.Tutar);
    public decimal KalanTutar => ToplamTutar - OdenenTutar;

    /// <summary>İptal edilmemiş bir rezervasyon verilen aralıkla çakışıyor mu?</summary>
    public bool Cakisir(DateTime baslangic, DateTime bitis) =>
        Durum != RezervasyonDurumu.Iptal && Baslangic < bitis && baslangic < Bitis;
}
