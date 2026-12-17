using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Exceptions;
using HaliSaha.Core.Interfaces;
using HaliSaha.Core.Models;
using HaliSaha.Core.Pricing;

namespace HaliSaha.Core.Services;

/// <summary>Rezervasyon, ürün kalemi ve ödeme iş kurallarının tamamı burada toplanır.</summary>
public sealed class RezervasyonServisi
{
    private readonly IUnitOfWorkFactory _fabrika;
    private readonly IFiyatHesaplayici _fiyat;
    private readonly TimeProvider _zaman;

    public RezervasyonServisi(IUnitOfWorkFactory fabrika, IFiyatHesaplayici fiyat, TimeProvider? zaman = null)
    {
        _fabrika = fabrika;
        _fiyat = fiyat;
        _zaman = zaman ?? TimeProvider.System;
    }

    private DateTime Simdi => _zaman.GetLocalNow().DateTime;

    // ---------- Sorgular ----------

    /// <summary>Verilen aralıkla kesişen tüm rezervasyonlar (iptaller dahil).</summary>
    public IReadOnlyList<RezervasyonSatiri> Listele(DateTime baslangic, DateTime bitis)
    {
        using var uow = _fabrika.Olustur();
        return uow.Rezervasyonlar.Sorgu()
            .Where(r => r.Baslangic < bitis && r.Bitis > baslangic)
            .OrderBy(r => r.Baslangic)
            .ToList()
            .Select(RezervasyonSatiri.Olustur)
            .ToList();
    }

    public RezervasyonDetayi DetayGetir(int id)
    {
        using var uow = _fabrika.Olustur();
        var r = uow.Rezervasyonlar.Sorgu().FirstOrDefault(x => x.Id == id)
                ?? throw new KayitBulunamadiException("Rezervasyon", id);
        return new RezervasyonDetayi
        {
            Ozet = RezervasyonSatiri.Olustur(r),
            Kalemler = r.Kalemler.Select(KalemSatiriOlustur).ToList(),
            Odemeler = r.Odemeler.OrderBy(o => o.Tarih).Select(o => OdemeSatiriOlustur(o, r)).ToList()
        };
    }

    public IReadOnlyList<OdemeSatiri> OdemeListele(DateTime baslangic, DateTime bitis)
    {
        using var uow = _fabrika.Olustur();
        return uow.Odemeler.Sorgu()
            .Where(o => o.Tarih >= baslangic && o.Tarih < bitis)
            .OrderByDescending(o => o.Tarih)
            .ToList()
            .Select(o => OdemeSatiriOlustur(o, o.Rezervasyon!))
            .ToList();
    }

    public FiyatSonucu FiyatOnizle(RezervasyonIstegi istek)
    {
        using var uow = _fabrika.Olustur();
        var saha = uow.Sahalar.Sorgu().FirstOrDefault(s => s.Id == istek.SahaId)
                   ?? throw new DogrulamaException("Lütfen bir saha seçin.");
        var musteri = uow.Musteriler.Sorgu().FirstOrDefault(m => m.Id == istek.MusteriId)
                      ?? throw new DogrulamaException("Lütfen bir müşteri seçin.");
        ZamanAraliginiDogrula(istek.Baslangic, istek.Bitis);
        return _fiyat.Hesapla(saha, musteri, istek.Baslangic, istek.Bitis);
    }

    /// <summary>
    /// Seçilen gün ve süre için sahanın boş başlangıç saatleri.
    /// <paramref name="haricRezervasyonId"/> verilirse o rezervasyon dolu sayılmaz (düzenleme sırasında kendi saatini seçebilsin diye).
    /// </summary>
    public IReadOnlyList<DateTime> BosSaatler(int sahaId, DateTime gun, int sureDakika = 60, int? haricRezervasyonId = null)
    {
        using var uow = _fabrika.Olustur();
        var acilis = IsletmeSaatleri.Acilis(gun);
        var kapanis = IsletmeSaatleri.Kapanis(gun);

        var dolu = uow.Rezervasyonlar.Sorgu()
            .Where(r => r.SahaId == sahaId && r.Durum != RezervasyonDurumu.Iptal
                        && r.Baslangic < kapanis && r.Bitis > acilis
                        && (haricRezervasyonId == null || r.Id != haricRezervasyonId))
            .ToList();

        var bos = new List<DateTime>();
        var sure = TimeSpan.FromMinutes(sureDakika);
        for (var t = acilis; t + sure <= kapanis; t = t.AddMinutes(IsletmeSaatleri.DilimDakika))
        {
            if (t < Simdi) continue;
            if (!dolu.Any(r => r.Cakisir(t, t + sure))) bos.Add(t);
        }
        return bos;
    }

    // ---------- Rezervasyon işlemleri ----------

    public RezervasyonSatiri Olustur(RezervasyonIstegi istek)
    {
        using var uow = _fabrika.Olustur();
        var (saha, musteri) = Dogrula(uow, istek, haricId: null);

        if (istek.Baslangic < Simdi.AddMinutes(-IsletmeSaatleri.DilimDakika))
            throw new DogrulamaException("Geçmiş bir saat için yeni rezervasyon oluşturulamaz.");

        var fiyat = _fiyat.Hesapla(saha, musteri, istek.Baslangic, istek.Bitis);
        var rezervasyon = new Rezervasyon
        {
            SahaId = saha.Id,
            MusteriId = musteri.Id,
            Baslangic = istek.Baslangic,
            Bitis = istek.Bitis,
            Durum = istek.Durum == RezervasyonDurumu.Iptal ? RezervasyonDurumu.Onaylandi : istek.Durum,
            SahaUcreti = fiyat.Toplam,
            Notlar = istek.Notlar,
            OlusturmaTarihi = Simdi
        };
        uow.Rezervasyonlar.Ekle(rezervasyon);
        uow.Kaydet();

        rezervasyon.Saha = saha;
        rezervasyon.Musteri = musteri;
        return RezervasyonSatiri.Olustur(rezervasyon);
    }

    public RezervasyonSatiri Guncelle(int id, RezervasyonIstegi istek)
    {
        using var uow = _fabrika.Olustur();
        var r = uow.Rezervasyonlar.Getir(id) ?? throw new KayitBulunamadiException("Rezervasyon", id);
        if (r.Durum == RezervasyonDurumu.Iptal)
            throw new IsKuraliException("İptal edilmiş rezervasyon düzenlenemez. Önce durumunu değiştirin.");

        var (saha, musteri) = Dogrula(uow, istek, haricId: id);
        var fiyat = _fiyat.Hesapla(saha, musteri, istek.Baslangic, istek.Bitis);

        r.SahaId = saha.Id;
        r.MusteriId = musteri.Id;
        r.Saha = saha;
        r.Musteri = musteri;
        r.Baslangic = istek.Baslangic;
        r.Bitis = istek.Bitis;
        r.SahaUcreti = fiyat.Toplam;
        r.Notlar = istek.Notlar;
        if (istek.Durum != RezervasyonDurumu.Iptal) r.Durum = istek.Durum;

        uow.Kaydet();
        return RezervasyonSatiri.Olustur(r);
    }

    /// <summary>Takvimde sürükle-bırak ile saha/saat değiştirme.</summary>
    public RezervasyonSatiri Tasi(int id, int yeniSahaId, DateTime yeniBaslangic, DateTime yeniBitis)
    {
        var mevcut = DetayGetir(id).Ozet;
        return Guncelle(id, new RezervasyonIstegi
        {
            SahaId = yeniSahaId,
            MusteriId = mevcut.MusteriId,
            Baslangic = yeniBaslangic,
            Bitis = yeniBitis,
            Durum = mevcut.Durum,
            Notlar = mevcut.Notlar
        });
    }

    public void DurumDegistir(int id, RezervasyonDurumu yeniDurum)
    {
        using var uow = _fabrika.Olustur();
        var r = uow.Rezervasyonlar.Getir(id) ?? throw new KayitBulunamadiException("Rezervasyon", id);
        if (r.Durum == yeniDurum) return;

        if (yeniDurum == RezervasyonDurumu.Iptal)
        {
            if (r.OdenenTutar > 0)
                throw new IsKuraliException(
                    "Ödemesi alınmış rezervasyon iptal edilemez. Önce ödemeleri silerek iadeyi kaydedin.");
            KalemleriIadeEt(uow, r);
        }
        else if (r.Durum == RezervasyonDurumu.Iptal)
        {
            // İptal edilmiş bir rezervasyonu geri açarken saat hâlâ boş mu?
            CakismaKontrolu(uow, r.SahaId, r.Baslangic, r.Bitis, haricId: r.Id);
        }

        r.Durum = yeniDurum;
        uow.Kaydet();
    }

    public void Sil(int id)
    {
        using var uow = _fabrika.Olustur();
        var r = uow.Rezervasyonlar.Getir(id) ?? throw new KayitBulunamadiException("Rezervasyon", id);
        if (r.Odemeler.Count > 0)
            throw new IsKuraliException("Ödemesi olan rezervasyon silinemez. Önce ödemeleri silin.");
        KalemleriIadeEt(uow, r);
        uow.Rezervasyonlar.Sil(r);
        uow.Kaydet();
    }

    // ---------- Ürün kalemleri ----------

    public void KalemEkle(int rezervasyonId, int urunId, int adet)
    {
        using var uow = _fabrika.Olustur();
        var r = uow.Rezervasyonlar.Getir(rezervasyonId)
                ?? throw new KayitBulunamadiException("Rezervasyon", rezervasyonId);
        if (r.Durum == RezervasyonDurumu.Iptal)
            throw new IsKuraliException("İptal edilmiş rezervasyona ürün eklenemez.");

        var urun = uow.Urunler.Getir(urunId) ?? throw new KayitBulunamadiException("Ürün", urunId);
        if (!urun.Aktif) throw new IsKuraliException($"'{urun.Ad}' pasif bir üründür.");

        urun.StokDus(adet);
        uow.Kalemler.Ekle(new RezervasyonKalemi
        {
            RezervasyonId = rezervasyonId,
            UrunId = urunId,
            Adet = adet,
            BirimFiyat = urun.Fiyat
        });
        uow.Kaydet();
    }

    public void KalemSil(int kalemId)
    {
        using var uow = _fabrika.Olustur();
        var kalem = uow.Kalemler.Getir(kalemId) ?? throw new KayitBulunamadiException("Kalem", kalemId);
        kalem.Urun?.StokEkle(kalem.Adet);
        uow.Kalemler.Sil(kalem);
        uow.Kaydet();
    }

    // ---------- Ödemeler ----------

    public void OdemeEkle(int rezervasyonId, decimal tutar, OdemeYontemi yontem, string? aciklama = null)
    {
        if (tutar <= 0) throw new DogrulamaException("Ödeme tutarı sıfırdan büyük olmalıdır.");

        using var uow = _fabrika.Olustur();
        var r = uow.Rezervasyonlar.Getir(rezervasyonId)
                ?? throw new KayitBulunamadiException("Rezervasyon", rezervasyonId);
        if (r.Durum == RezervasyonDurumu.Iptal)
            throw new IsKuraliException("İptal edilmiş rezervasyon için ödeme alınamaz.");
        if (tutar > r.KalanTutar)
            throw new IsKuraliException($"Ödeme tutarı kalan borcu ({r.KalanTutar:N2} ₺) aşamaz.");

        uow.Odemeler.Ekle(new Odeme
        {
            RezervasyonId = rezervasyonId,
            Tutar = tutar,
            Yontem = yontem,
            Tarih = Simdi,
            Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim()
        });
        uow.Kaydet();
    }

    public void OdemeSil(int odemeId)
    {
        using var uow = _fabrika.Olustur();
        var odeme = uow.Odemeler.Getir(odemeId) ?? throw new KayitBulunamadiException("Ödeme", odemeId);
        uow.Odemeler.Sil(odeme);
        uow.Kaydet();
    }

    // ---------- İç yardımcılar ----------

    private (Saha saha, Musteri musteri) Dogrula(IUnitOfWork uow, RezervasyonIstegi istek, int? haricId)
    {
        var saha = uow.Sahalar.Getir(istek.SahaId) ?? throw new DogrulamaException("Lütfen bir saha seçin.");
        var musteri = uow.Musteriler.Getir(istek.MusteriId) ?? throw new DogrulamaException("Lütfen bir müşteri seçin.");
        if (!saha.Aktif) throw new IsKuraliException($"'{saha.Ad}' şu an kullanım dışı.");
        if (!musteri.Aktif) throw new IsKuraliException($"'{musteri.AdSoyad}' pasif bir müşteridir.");

        ZamanAraliginiDogrula(istek.Baslangic, istek.Bitis);
        CakismaKontrolu(uow, saha.Id, istek.Baslangic, istek.Bitis, haricId);
        return (saha, musteri);
    }

    private static void ZamanAraliginiDogrula(DateTime baslangic, DateTime bitis)
    {
        if (bitis <= baslangic)
            throw new DogrulamaException("Bitiş saati başlangıç saatinden sonra olmalıdır.");

        if (baslangic.Minute % IsletmeSaatleri.DilimDakika != 0 || baslangic.Second != 0)
            throw new DogrulamaException("Rezervasyonlar tam saat veya buçukta başlamalıdır.");

        var sure = (bitis - baslangic).TotalMinutes;
        if (sure % IsletmeSaatleri.DilimDakika != 0)
            throw new DogrulamaException("Rezervasyon süresi 30 dakikanın katları olmalıdır.");
        if (sure < IsletmeSaatleri.EnKisaSureDakika || sure > IsletmeSaatleri.EnUzunSureDakika)
            throw new DogrulamaException(
                $"Rezervasyon süresi {IsletmeSaatleri.EnKisaSureDakika / 60} ile {IsletmeSaatleri.EnUzunSureDakika / 60} saat arasında olmalıdır.");

        if (baslangic < IsletmeSaatleri.Acilis(baslangic) || bitis > IsletmeSaatleri.Kapanis(baslangic))
            throw new DogrulamaException(
                $"Çalışma saatleri {IsletmeSaatleri.AcilisSaati:00}:00 - {IsletmeSaatleri.KapanisSaati % 24:00}:00 arasındadır.");
    }

    private static void CakismaKontrolu(IUnitOfWork uow, int sahaId, DateTime baslangic, DateTime bitis, int? haricId)
    {
        var cakisan = uow.Rezervasyonlar.Sorgu()
            .Where(r => r.SahaId == sahaId && r.Durum != RezervasyonDurumu.Iptal
                        && r.Baslangic < bitis && r.Bitis > baslangic
                        && (haricId == null || r.Id != haricId))
            .OrderBy(r => r.Baslangic)
            .FirstOrDefault();

        if (cakisan != null)
            throw new RezervasyonCakismaException(cakisan.Saha?.Ad ?? "Seçilen", cakisan.Baslangic, cakisan.Bitis);
    }

    private static void KalemleriIadeEt(IUnitOfWork uow, Rezervasyon r)
    {
        foreach (var kalem in r.Kalemler.ToList())
        {
            kalem.Urun?.StokEkle(kalem.Adet);
            uow.Kalemler.Sil(kalem);
        }
    }

    private static KalemSatiri KalemSatiriOlustur(RezervasyonKalemi k) => new()
    {
        Id = k.Id,
        UrunId = k.UrunId,
        UrunAdi = k.Urun?.Ad ?? "",
        Adet = k.Adet,
        BirimFiyat = k.BirimFiyat,
        Tutar = k.Tutar
    };

    private static OdemeSatiri OdemeSatiriOlustur(Odeme o, Rezervasyon r) => new()
    {
        Id = o.Id,
        RezervasyonId = r.Id,
        Tarih = o.Tarih,
        MusteriAdSoyad = r.Musteri?.AdSoyad ?? "",
        SahaAdi = r.Saha?.Ad ?? "",
        RezervasyonBaslangic = r.Baslangic,
        Tutar = o.Tutar,
        Yontem = o.Yontem,
        Aciklama = o.Aciklama
    };
}
