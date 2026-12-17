using HaliSaha.Core.Enums;
using HaliSaha.Core.Exceptions;
using HaliSaha.Core.Helpers;

namespace HaliSaha.Core.Entities;

/// <summary>Kantinde satılan ürün veya kiralanan ekipman (su, forma, top, kramponluk vb.).</summary>
public class Urun : BaseEntity
{
    public const int KritikStokSeviyesi = 5;

    private string _ad = "";
    private decimal _fiyat;
    private int _stok;

    public string Ad
    {
        get => _ad;
        set => _ad = Dogrulayici.ZorunluMetin(value, "Ürün adı", 60);
    }

    public UrunKategorisi Kategori { get; set; } = UrunKategorisi.Icecek;

    public decimal Fiyat
    {
        get => _fiyat;
        set => _fiyat = value >= 0 ? value : throw new DogrulamaException("Fiyat negatif olamaz.");
    }

    public int Stok
    {
        get => _stok;
        set => _stok = value >= 0 ? value : throw new DogrulamaException("Stok negatif olamaz.");
    }

    public bool Aktif { get; set; } = true;

    public bool StokKritik => Stok <= KritikStokSeviyesi;

    public void StokDus(int adet)
    {
        if (adet <= 0) throw new DogrulamaException("Adet sıfırdan büyük olmalıdır.");
        if (adet > Stok) throw new StokYetersizException(Ad, Stok, adet);
        Stok -= adet;
    }

    public void StokEkle(int adet)
    {
        if (adet <= 0) throw new DogrulamaException("Adet sıfırdan büyük olmalıdır.");
        Stok += adet;
    }
}

public class RezervasyonKalemi : BaseEntity
{
    public int RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }

    public int UrunId { get; set; }
    public Urun? Urun { get; set; }

    public int Adet { get; set; }

    /// <summary>Satış anındaki birim fiyat (ürün fiyatı sonradan değişse de geçmiş kayıt bozulmaz).</summary>
    public decimal BirimFiyat { get; set; }

    public decimal Tutar => Adet * BirimFiyat;
}
