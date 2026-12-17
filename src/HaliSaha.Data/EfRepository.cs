using HaliSaha.Core.Entities;
using HaliSaha.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data;

/// <summary>IRepository&lt;T&gt; arayüzünün Entity Framework Core gerçekleştirmesi.</summary>
internal sealed class EfRepository<T> : IRepository<T> where T : BaseEntity
{
    private readonly DbContext _baglam;
    private readonly Func<IQueryable<T>, IQueryable<T>> _iliskiler;

    public EfRepository(DbContext baglam, Func<IQueryable<T>, IQueryable<T>>? iliskiler = null)
    {
        _baglam = baglam;
        _iliskiler = iliskiler ?? (q => q);
    }

    public IQueryable<T> Sorgu() => _iliskiler(_baglam.Set<T>()).AsNoTracking();

    public T? Getir(int id) => _iliskiler(_baglam.Set<T>()).FirstOrDefault(e => e.Id == id);

    public void Ekle(T varlik) => _baglam.Set<T>().Add(varlik);

    public void Guncelle(T varlik) => _baglam.Set<T>().Update(varlik);

    public void Sil(T varlik) => _baglam.Set<T>().Remove(varlik);
}
