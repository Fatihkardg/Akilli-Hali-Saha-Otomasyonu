using HaliSaha.Core.Enums;

namespace HaliSaha.Core.Entities;

public class Odeme : BaseEntity
{
    public int RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }

    public decimal Tutar { get; set; }
    public OdemeYontemi Yontem { get; set; } = OdemeYontemi.Nakit;
    public DateTime Tarih { get; set; } = DateTime.Now;
    public string? Aciklama { get; set; }
}
