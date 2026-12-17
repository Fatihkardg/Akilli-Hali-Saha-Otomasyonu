namespace HaliSaha.Core.Entities;

/// <summary>Tüm veritabanı varlıklarının ortak atası (soyut sınıf).</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}
