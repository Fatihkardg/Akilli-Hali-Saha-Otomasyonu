using HaliSaha.Core.Entities;

namespace HaliSaha.Core.Interfaces;

/// <summary>Genel (generic) depo arayüzü. İş mantığı katmanı veritabanı teknolojisini bilmez.</summary>
public interface IRepository<T> where T : BaseEntity
{
    /// <summary>İlişkili kayıtlarıyla birlikte, izlenmeyen (salt okunur) sorgu.</summary>
    IQueryable<T> Sorgu();

    /// <summary>İlişkili kayıtlarıyla birlikte, değiştirilebilir (izlenen) tek kayıt.</summary>
    T? Getir(int id);

    void Ekle(T varlik);
    void Guncelle(T varlik);
    void Sil(T varlik);
}

/// <summary>Bir iş birimi: aynı veritabanı bağlantısı üzerinde birden fazla depoyu ve tek bir Kaydet çağrısını sunar.</summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<Musteri> Musteriler { get; }
    IRepository<Saha> Sahalar { get; }
    IRepository<Urun> Urunler { get; }
    IRepository<Rezervasyon> Rezervasyonlar { get; }
    IRepository<RezervasyonKalemi> Kalemler { get; }
    IRepository<Odeme> Odemeler { get; }

    void Kaydet();
}

public interface IUnitOfWorkFactory
{
    IUnitOfWork Olustur();
}
