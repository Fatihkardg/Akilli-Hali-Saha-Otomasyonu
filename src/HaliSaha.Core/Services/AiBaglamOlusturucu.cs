using System.Text;
using HaliSaha.Core.Enums;
using HaliSaha.Core.Interfaces;

namespace HaliSaha.Core.Services;

/// <summary>
/// Yapay zeka asistanına gönderilecek işletme özetini hazırlar.
/// Gizlilik gereği telefon, e-posta ve müşterilerin tam adı gönderilmez; yalnızca "Ahmet K." gibi kısaltılmış ad kullanılır.
/// </summary>
public sealed class AiBaglamOlusturucu
{
    private readonly IUnitOfWorkFactory _fabrika;
    private readonly RaporServisi _rapor;
    private readonly RezervasyonServisi _rezervasyon;
    private readonly TimeProvider _zaman;

    public AiBaglamOlusturucu(IUnitOfWorkFactory fabrika, RaporServisi rapor, RezervasyonServisi rezervasyon,
        TimeProvider? zaman = null)
    {
        _fabrika = fabrika;
        _rapor = rapor;
        _rezervasyon = rezervasyon;
        _zaman = zaman ?? TimeProvider.System;
    }

    public string SistemTalimati() => """
        Sen bir halı saha tesisinin yönetim asistanısın. Türkçe, kısa, net ve samimi cevap ver.
        Aşağıdaki işletme verisini kullan; verilmeyen bilgiyi uydurma, bilmiyorsan söyle.
        Tutarları "₺" ile, saatleri 24 saat biçiminde yaz. Müşteri iletişim mesajı istenirse
        WhatsApp'a yapıştırılabilecek kısa bir metin üret.
        """;

    public string Olustur()
    {
        var simdi = _zaman.GetLocalNow().DateTime;
        var bugun = simdi.Date;
        var sb = new StringBuilder();

        sb.AppendLine($"Şu an: {simdi:dddd, dd MMMM yyyy HH:mm}");
        sb.AppendLine($"Çalışma saatleri: {IsletmeSaatleri.AcilisSaati:00}:00 - {IsletmeSaatleri.KapanisSaati % 24:00}:00, rezervasyon süresi 1-3 saat.");

        var ozet = _rapor.Ozet();
        sb.AppendLine();
        sb.AppendLine("== Genel durum ==");
        sb.AppendLine($"Bugün {ozet.BugunRezervasyon} rezervasyon ({ozet.BugunKalanRezervasyon} tanesi henüz oynanmadı).");
        sb.AppendLine($"Bugünkü tahsilat: {ozet.BugunTahsilat:N0} ₺ | Bu ay tahsilat: {ozet.AyTahsilat:N0} ₺ | Bekleyen alacak: {ozet.BekleyenAlacak:N0} ₺");
        sb.AppendLine($"Stoğu kritik seviyedeki ürün sayısı: {ozet.DusukStokUrun}");

        sb.AppendLine();
        sb.AppendLine("== Önümüzdeki 3 günün programı (iptaller hariç) ==");
        var program = _rezervasyon.Listele(bugun, bugun.AddDays(3))
            .Where(r => r.Durum != RezervasyonDurumu.Iptal)
            .ToList();
        if (program.Count == 0) sb.AppendLine("Kayıtlı rezervasyon yok.");
        foreach (var r in program)
            sb.AppendLine(
                $"- {r.Baslangic:dd.MM ddd HH:mm}-{r.Bitis:HH:mm} | {r.SahaAdi} | {KisaAd(r.MusteriAdSoyad)} | {r.DurumMetni} | toplam {r.ToplamTutar:N0} ₺, kalan {r.KalanTutar:N0} ₺");

        sb.AppendLine();
        sb.AppendLine("== Yarın için boş başlangıç saatleri (1 saatlik) ==");
        using (var uow = _fabrika.Olustur())
        {
            foreach (var saha in uow.Sahalar.Sorgu().Where(s => s.Aktif).OrderBy(s => s.Ad).ToList())
            {
                var bos = _rezervasyon.BosSaatler(saha.Id, bugun.AddDays(1));
                sb.AppendLine($"- {saha.Ad} ({saha.Tur}, {saha.KapasiteMetni}, {saha.SaatlikUcret:N0} ₺/saat): " +
                              (bos.Count == 0 ? "boş saat yok" : string.Join(", ", bos.Select(b => b.ToString("HH:mm")))));
            }

            sb.AppendLine();
            sb.AppendLine("== Stok ==");
            foreach (var u in uow.Urunler.Sorgu().Where(u => u.Aktif).ToList().OrderBy(u => u.Stok).Take(8))
                sb.AppendLine($"- {u.Ad}: {u.Stok} adet{(u.StokKritik ? " (KRİTİK)" : "")}");
        }

        sb.AppendLine();
        sb.AppendLine("== Son 7 gün tahsilat ==");
        foreach (var g in _rapor.GelirSerisi(bugun.AddDays(-6), bugun))
            sb.AppendLine($"- {g.Tarih:dd.MM ddd}: {g.Tutar:N0} ₺");

        sb.AppendLine();
        sb.AppendLine("== Son 30 gün saha doluluğu ==");
        foreach (var d in _rapor.SahaDoluluk(bugun.AddDays(-29), bugun))
            sb.AppendLine($"- {d.SahaAdi}: %{d.DolulukYuzdesi:N1} ({d.RezerveSaat:N0}/{d.MusaitSaat:N0} saat)");

        return sb.ToString();
    }

    /// <summary>"Ahmet Yılmaz" → "Ahmet Y."</summary>
    private static string KisaAd(string adSoyad)
    {
        var parcalar = adSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parcalar.Length < 2 ? adSoyad : $"{parcalar[0]} {parcalar[^1][0]}.";
    }
}
