using HaliSaha.Core.Entities;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Pricing;

namespace HaliSaha.Data;

/// <summary>Veritabanını oluşturur ve boşsa gerçekçi örnek verilerle doldurur.</summary>
public static class VeritabaniBaslatici
{
    public static void Baslat(EfUnitOfWorkFactory fabrika, bool ornekVeriYukle = true, TimeProvider? zaman = null)
    {
        using var db = fabrika.BaglamOlustur();
        db.Database.EnsureCreated();

        if (ornekVeriYukle && !db.Sahalar.Any() && !db.Musteriler.Any())
            OrnekVeriYukle(db, zaman ?? TimeProvider.System);
    }

    private static void OrnekVeriYukle(HaliSahaDbContext db, TimeProvider zaman)
    {
        var simdi = zaman.GetLocalNow().DateTime;
        var bugun = simdi.Date;
        var rnd = new Random(2026);
        var fiyat = FiyatHesaplayici.Varsayilan();

        // ---- Sahalar ----
        Saha[] sahalar =
        {
            new AcikSaha { Ad = "Açık Saha 1", Kapasite = 7, SaatlikUcret = 800, Aciklama = "Suni çim, projektör aydınlatma" },
            new AcikSaha { Ad = "Açık Saha 2", Kapasite = 7, SaatlikUcret = 800, Aciklama = "Suni çim, tribünlü" },
            new KapaliSaha { Ad = "Kapalı Saha 1", Kapasite = 6, SaatlikUcret = 1000, Aciklama = "Isıtmalı, soyunma odalı" },
            new KapaliSaha { Ad = "Kapalı Saha 2 (VIP)", Kapasite = 8, SaatlikUcret = 1200, Aciklama = "Geniş saha, duş ve kafeterya erişimi" }
        };
        db.Sahalar.AddRange(sahalar);

        // ---- Ürünler ----
        Urun[] urunler =
        {
            new() { Ad = "Su (0,5 L)", Kategori = UrunKategorisi.Icecek, Fiyat = 10, Stok = 600 },
            new() { Ad = "Soda", Kategori = UrunKategorisi.Icecek, Fiyat = 20, Stok = 400 },
            new() { Ad = "Gazlı içecek", Kategori = UrunKategorisi.Icecek, Fiyat = 35, Stok = 400 },
            new() { Ad = "Enerji içeceği", Kategori = UrunKategorisi.Icecek, Fiyat = 60, Stok = 4 },
            new() { Ad = "Tost", Kategori = UrunKategorisi.Yiyecek, Fiyat = 70, Stok = 250 },
            new() { Ad = "Çikolata", Kategori = UrunKategorisi.Yiyecek, Fiyat = 30, Stok = 250 },
            new() { Ad = "Yelek kiralama (takım)", Kategori = UrunKategorisi.Ekipman, Fiyat = 50, Stok = 120 },
            new() { Ad = "Top kiralama", Kategori = UrunKategorisi.Ekipman, Fiyat = 40, Stok = 3 }
        };
        db.Urunler.AddRange(urunler);

        // ---- Müşteriler (tamamen kurgusal) ----
        (string ad, string soyad, MusteriTipi tip)[] kisiler =
        {
            ("Ahmet", "Yılmaz", MusteriTipi.Takim), ("Mehmet", "Kaya", MusteriTipi.Abone),
            ("Mustafa", "Demir", MusteriTipi.Normal), ("Emre", "Çelik", MusteriTipi.Abone),
            ("Burak", "Şahin", MusteriTipi.Normal), ("Can", "Aydın", MusteriTipi.Takim),
            ("Oğuz", "Arslan", MusteriTipi.Normal), ("Kerem", "Doğan", MusteriTipi.Normal),
            ("Serkan", "Koç", MusteriTipi.Abone), ("Volkan", "Öztürk", MusteriTipi.Normal),
            ("Barış", "Yıldız", MusteriTipi.Normal), ("Cem", "Polat", MusteriTipi.Takim),
            ("Tolga", "Er", MusteriTipi.Normal), ("Uğur", "Kılıç", MusteriTipi.Abone)
        };
        var musteriler = kisiler
            .Select((k, i) => new Musteri
            {
                Ad = k.ad, Soyad = k.soyad, Tip = k.tip,
                Telefon = $"0532000{i + 1:0000}",
                Eposta = $"{k.ad.ToLowerInvariant().Replace('ı', 'i').Replace('ö', 'o').Replace('ü', 'u').Replace('ş', 's').Replace('ç', 'c').Replace('ğ', 'g')}{i + 1}@ornek.test"
            })
            .ToArray();
        db.Musteriler.AddRange(musteriler);
        db.SaveChanges();

        // ---- Rezervasyonlar: geçmiş 14 gün + gelecek 7 gün ----
        int[] baslangicSaatleri = { 10, 12, 14, 17, 18, 19, 20, 21, 22 };
        var yontemler = Enum.GetValues<OdemeYontemi>();

        for (var gunFarki = -14; gunFarki <= 7; gunFarki++)
        {
            var gun = bugun.AddDays(gunFarki);
            foreach (var saha in sahalar)
            {
                var doluBitisleri = new List<(DateTime bas, DateTime bit)>();
                foreach (var saat in baslangicSaatleri.OrderBy(_ => rnd.Next()))
                {
                    var doluluk = gunFarki > 0 ? 0.35 : 0.55;
                    if (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) doluluk += 0.2;
                    if (rnd.NextDouble() > doluluk) continue;

                    var bas = gun.AddHours(saat);
                    var sureSaat = rnd.NextDouble() < 0.2 ? 2 : 1;
                    var bit = bas.AddHours(sureSaat);
                    if (bit > gun.AddHours(24)) continue;
                    if (doluBitisleri.Any(d => d.bas < bit && bas < d.bit)) continue;
                    doluBitisleri.Add((bas, bit));

                    var musteri = musteriler[rnd.Next(musteriler.Length)];
                    var sonuc = fiyat.Hesapla(saha, musteri, bas, bit);

                    RezervasyonDurumu durum;
                    if (bit <= simdi) durum = rnd.NextDouble() < 0.1 ? RezervasyonDurumu.Iptal : RezervasyonDurumu.Tamamlandi;
                    else durum = rnd.NextDouble() < 0.25 ? RezervasyonDurumu.Beklemede : RezervasyonDurumu.Onaylandi;

                    var rez = new Rezervasyon
                    {
                        Saha = saha, Musteri = musteri, Baslangic = bas, Bitis = bit,
                        Durum = durum, SahaUcreti = sonuc.Toplam,
                        OlusturmaTarihi = bas.AddDays(-rnd.Next(1, 5)),
                    };

                    // Ürün kalemleri (iptal olmayanlarda)
                    if (durum != RezervasyonDurumu.Iptal && rnd.NextDouble() < 0.6)
                    {
                        for (var i = rnd.Next(1, 3); i > 0; i--)
                        {
                            var urun = urunler[rnd.Next(0, 7)];
                            var adet = rnd.Next(2, 8);
                            if (urun.Stok - adet < 6) continue;
                            urun.Stok -= adet;
                            rez.Kalemler.Add(new RezervasyonKalemi { Urun = urun, Adet = adet, BirimFiyat = urun.Fiyat });
                        }
                    }

                    // Ödemeler
                    if (durum == RezervasyonDurumu.Tamamlandi)
                    {
                        var oran = rnd.NextDouble();
                        if (oran < 0.8) rez.Odemeler.Add(Odeme(rez.ToplamTutar, bit, yontemler, rnd));
                        else if (oran < 0.92) rez.Odemeler.Add(Odeme(Math.Round(rez.ToplamTutar / 2m / 5m) * 5m, bit, yontemler, rnd));
                    }
                    else if (durum == RezervasyonDurumu.Onaylandi && rnd.NextDouble() < 0.4)
                    {
                        rez.Odemeler.Add(Odeme(Math.Round(rez.SahaUcreti * 0.3m / 5m) * 5m, rez.OlusturmaTarihi, yontemler, rnd, "Kapora"));
                    }

                    db.Rezervasyonlar.Add(rez);
                }
            }
        }
        db.SaveChanges();
    }

    private static Odeme Odeme(decimal tutar, DateTime tarih, OdemeYontemi[] yontemler, Random rnd, string? aciklama = null) => new()
    {
        Tutar = tutar,
        Tarih = tarih,
        Yontem = yontemler[rnd.Next(yontemler.Length)],
        Aciklama = aciklama
    };
}
