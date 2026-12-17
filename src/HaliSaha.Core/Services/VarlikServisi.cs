using HaliSaha.Core.Entities;
using HaliSaha.Core.Exceptions;
using HaliSaha.Core.Interfaces;

namespace HaliSaha.Core.Services;

/// <summary>
/// Basit CRUD varlıkları (müşteri, saha, ürün) için ortak servis taslağı.
/// Şablon metot deseni: türetilmiş sınıflar yalnızca doğrulama ve silme kurallarını özelleştirir.
/// </summary>
public abstract class VarlikServisi<T> where T : BaseEntity
{
    protected readonly IUnitOfWorkFactory _fabrika;

    protected VarlikServisi(IUnitOfWorkFactory fabrika) => _fabrika = fabrika;

    protected abstract string VarlikAdi { get; }
    protected abstract IRepository<T> Depo(IUnitOfWork uow);

    /// <summary>Kaydetmeden önce çalışır; kural ihlalinde HaliSahaException fırlatmalıdır.</summary>
    protected virtual void Dogrula(T varlik, IUnitOfWork uow) { }

    /// <summary>Silmeden önce çalışır; silinemiyorsa IsKuraliException fırlatmalıdır.</summary>
    protected virtual void SilmeKontrolu(T varlik, IUnitOfWork uow) { }

    public IReadOnlyList<T> Listele()
    {
        using var uow = _fabrika.Olustur();
        return Depo(uow).Sorgu().ToList();
    }

    public T Getir(int id)
    {
        using var uow = _fabrika.Olustur();
        return Depo(uow).Sorgu().FirstOrDefault(v => v.Id == id)
               ?? throw new KayitBulunamadiException(VarlikAdi, id);
    }

    public void Kaydet(T varlik)
    {
        using var uow = _fabrika.Olustur();
        Dogrula(varlik, uow);
        if (varlik.Id == 0) Depo(uow).Ekle(varlik);
        else Depo(uow).Guncelle(varlik);
        uow.Kaydet();
    }

    public void Sil(int id)
    {
        using var uow = _fabrika.Olustur();
        var depo = Depo(uow);
        var varlik = depo.Getir(id) ?? throw new KayitBulunamadiException(VarlikAdi, id);
        SilmeKontrolu(varlik, uow);
        depo.Sil(varlik);
        uow.Kaydet();
    }
}

public sealed class MusteriServisi : VarlikServisi<Musteri>
{
    public MusteriServisi(IUnitOfWorkFactory fabrika) : base(fabrika) { }

    protected override string VarlikAdi => "Müşteri";
    protected override IRepository<Musteri> Depo(IUnitOfWork uow) => uow.Musteriler;

    protected override void Dogrula(Musteri m, IUnitOfWork uow)
    {
        if (uow.Musteriler.Sorgu().Any(x => x.Telefon == m.Telefon && x.Id != m.Id))
            throw new DogrulamaException($"{m.TelefonGosterim} numarası başka bir müşteriye ait.");
    }

    protected override void SilmeKontrolu(Musteri m, IUnitOfWork uow)
    {
        if (uow.Rezervasyonlar.Sorgu().Any(r => r.MusteriId == m.Id))
            throw new IsKuraliException(
                "Rezervasyon geçmişi olan müşteri silinemez. Müşteriyi silmek yerine 'Aktif' işaretini kaldırabilirsiniz.");
    }
}

public sealed class SahaServisi : VarlikServisi<Saha>
{
    public SahaServisi(IUnitOfWorkFactory fabrika) : base(fabrika) { }

    protected override string VarlikAdi => "Saha";
    protected override IRepository<Saha> Depo(IUnitOfWork uow) => uow.Sahalar;

    protected override void Dogrula(Saha s, IUnitOfWork uow)
    {
        if (uow.Sahalar.Sorgu().Any(x => x.Ad == s.Ad && x.Id != s.Id))
            throw new DogrulamaException($"'{s.Ad}' adında başka bir saha zaten var.");
    }

    protected override void SilmeKontrolu(Saha s, IUnitOfWork uow)
    {
        if (uow.Rezervasyonlar.Sorgu().Any(r => r.SahaId == s.Id))
            throw new IsKuraliException(
                "Rezervasyonu olan saha silinemez. Sahayı kullanım dışı bırakmak için 'Aktif' işaretini kaldırın.");
    }
}

public sealed class UrunServisi : VarlikServisi<Urun>
{
    public UrunServisi(IUnitOfWorkFactory fabrika) : base(fabrika) { }

    protected override string VarlikAdi => "Ürün";
    protected override IRepository<Urun> Depo(IUnitOfWork uow) => uow.Urunler;

    protected override void Dogrula(Urun u, IUnitOfWork uow)
    {
        if (uow.Urunler.Sorgu().Any(x => x.Ad == u.Ad && x.Id != u.Id))
            throw new DogrulamaException($"'{u.Ad}' adında başka bir ürün zaten var.");
    }

    /// <summary>Depoya yeni mal girişi: stoğu artırır.</summary>
    public void StokEkle(int urunId, int adet)
    {
        using var uow = _fabrika.Olustur();
        var urun = uow.Urunler.Getir(urunId) ?? throw new KayitBulunamadiException(VarlikAdi, urunId);
        urun.StokEkle(adet);
        uow.Kaydet();
    }

    protected override void SilmeKontrolu(Urun u, IUnitOfWork uow)
    {
        if (uow.Kalemler.Sorgu().Any(k => k.UrunId == u.Id))
            throw new IsKuraliException(
                "Satış geçmişi olan ürün silinemez. Ürünü pasif yapabilirsiniz.");
    }
}
