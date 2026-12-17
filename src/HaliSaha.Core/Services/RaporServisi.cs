using HaliSaha.Core.Enums;
using HaliSaha.Core.Interfaces;
using HaliSaha.Core.Models;

namespace HaliSaha.Core.Services;

/// <summary>Panel özetleri ve rapor ekranları için toplulaştırılmış veriler.</summary>
public sealed class RaporServisi
{
    private readonly IUnitOfWorkFactory _fabrika;
    private readonly TimeProvider _zaman;

    public RaporServisi(IUnitOfWorkFactory fabrika, TimeProvider? zaman = null)
    {
        _fabrika = fabrika;
        _zaman = zaman ?? TimeProvider.System;
    }

    private DateTime Simdi => _zaman.GetLocalNow().DateTime;

    public GenelOzet Ozet()
    {
        var simdi = Simdi;
        var bugun = simdi.Date;
        var yarin = bugun.AddDays(1);
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);

        using var uow = _fabrika.Olustur();

        var bugunRez = uow.Rezervasyonlar.Sorgu()
            .Where(r => r.Baslangic >= bugun && r.Baslangic < yarin && r.Durum != RezervasyonDurumu.Iptal)
            .ToList();

        // SQLite decimal toplamını sunucuda yapamadığı için ödemeleri belleğe alıp topluyoruz.
        var aylikOdemeler = uow.Odemeler.Sorgu()
            .Where(o => o.Tarih >= ayBasi && o.Tarih < yarin)
            .ToList();

        var alacak = uow.Rezervasyonlar.Sorgu()
            .Where(r => r.Baslangic < yarin && r.Durum != RezervasyonDurumu.Iptal)
            .ToList()
            .Sum(r => Math.Max(0m, r.KalanTutar));

        var dusukStok = uow.Urunler.Sorgu().Where(u => u.Aktif).ToList().Count(u => u.StokKritik);

        return new GenelOzet
        {
            BugunRezervasyon = bugunRez.Count,
            BugunKalanRezervasyon = bugunRez.Count(r => r.Bitis > simdi),
            BugunTahsilat = aylikOdemeler.Where(o => o.Tarih >= bugun).Sum(o => o.Tutar),
            AyTahsilat = aylikOdemeler.Sum(o => o.Tutar),
            BekleyenAlacak = alacak,
            DusukStokUrun = dusukStok
        };
    }

    /// <summary>Başlangıç ve bitiş günleri dahil, her gün için tahsilat toplamı.</summary>
    public IReadOnlyList<GunlukGelir> GelirSerisi(DateTime baslangicGunu, DateTime bitisGunu)
    {
        var bas = baslangicGunu.Date;
        var son = bitisGunu.Date.AddDays(1);

        using var uow = _fabrika.Olustur();
        var odemeler = uow.Odemeler.Sorgu().Where(o => o.Tarih >= bas && o.Tarih < son).ToList();
        var gunlukToplam = odemeler.GroupBy(o => o.Tarih.Date).ToDictionary(g => g.Key, g => g.Sum(o => o.Tutar));

        var sonuc = new List<GunlukGelir>();
        for (var gun = bas; gun < son; gun = gun.AddDays(1))
            sonuc.Add(new GunlukGelir { Tarih = gun, Tutar = gunlukToplam.GetValueOrDefault(gun) });
        return sonuc;
    }

    public IReadOnlyList<SahaDolulukSatiri> SahaDoluluk(DateTime baslangicGunu, DateTime bitisGunu)
    {
        var bas = baslangicGunu.Date;
        var son = bitisGunu.Date.AddDays(1);
        var gunSayisi = (son - bas).Days;

        using var uow = _fabrika.Olustur();
        var sahalar = uow.Sahalar.Sorgu().Where(s => s.Aktif).OrderBy(s => s.Ad).ToList();
        var rezervasyonlar = uow.Rezervasyonlar.Sorgu()
            .Where(r => r.Baslangic < son && r.Bitis > bas && r.Durum != RezervasyonDurumu.Iptal)
            .ToList();

        return sahalar.Select(s => new SahaDolulukSatiri
        {
            SahaAdi = s.Ad,
            MusaitSaat = gunSayisi * IsletmeSaatleri.GunlukCalismaSaati,
            RezerveSaat = rezervasyonlar
                .Where(r => r.SahaId == s.Id)
                .Sum(r => (Min(r.Bitis, son) - Max(r.Baslangic, bas)).TotalHours)
        }).ToList();
    }

    public IReadOnlyList<MusteriOzetSatiri> EnIyiMusteriler(DateTime baslangicGunu, DateTime bitisGunu, int adet = 10)
    {
        var bas = baslangicGunu.Date;
        var son = bitisGunu.Date.AddDays(1);

        using var uow = _fabrika.Olustur();
        return uow.Rezervasyonlar.Sorgu()
            .Where(r => r.Baslangic >= bas && r.Baslangic < son && r.Durum != RezervasyonDurumu.Iptal)
            .ToList()
            .GroupBy(r => r.MusteriId)
            .Select(g => new MusteriOzetSatiri
            {
                MusteriId = g.Key,
                AdSoyad = g.First().Musteri?.AdSoyad ?? "",
                RezervasyonSayisi = g.Count(),
                ToplamHarcama = g.Sum(r => r.ToplamTutar)
            })
            .OrderByDescending(m => m.ToplamHarcama)
            .Take(adet)
            .ToList();
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
}
