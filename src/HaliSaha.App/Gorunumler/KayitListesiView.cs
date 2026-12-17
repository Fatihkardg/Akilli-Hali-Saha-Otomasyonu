using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using HaliSaha.App.Altyapi;
using HaliSaha.Core.Entities;
using HaliSaha.Core.Exceptions;
using HaliSaha.Core.Services;

namespace HaliSaha.App.Gorunumler;

/// <summary>Ana penceredeki her sayfanın uyguladığı sözleşme.</summary>
public interface IGorunum
{
    string Baslik { get; }
    void Yenile();
}

/// <summary>
/// Müşteri, saha ve ürün listeleri için ortak, genel (generic) ve soyut ekran taslağı.
/// Türetilmiş sınıflar yalnızca kolonları, düzenleme formunu ve servisi tanımlar.
/// </summary>
public abstract class KayitListesiView<T> : XtraUserControl, IGorunum where T : BaseEntity
{
    private readonly AracCubugu _aracCubugu = new();
    private readonly LabelControl _sayac = new() { Margin = new Padding(16, 10, 0, 0) };

    protected GridControl Grid { get; }
    protected GridView Tablo => Grid.Gorunum();

    protected KayitListesiView(string baslik)
    {
        Baslik = baslik;
        Dock = DockStyle.Fill;

        Grid = GridYardimcisi.OlusturGrid();
        Controls.Add(Grid);
        Controls.Add(_aracCubugu);

        _sayac.Appearance.ForeColor = Color.Gray;

        Dugme("Yeni", "outlook inspired/new", Yeni);
        Dugme("Düzenle", "icon builder/actions_edit", Duzenle);
        Dugme("Sil", "outlook inspired/delete", Sil);
        Dugme("Yenile", "icon builder/actions_refresh", Yenile);
        _aracCubugu.Controls.Add(_sayac);
        // Kolonlar türetilmiş sınıfın kurucusu çalışmadan tanımlanamaz; ilk Yenile çağrısında kurulur.
        Tablo.DoubleClick += (_, _) =>
        {
            var hit = Tablo.CalcHitInfo(Grid.PointToClient(MousePosition));
            if (hit.InRow) Duzenle();
        };
        Tablo.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && Tablo.GetRow(e.RowHandle) is T v && PasifMi(v))
                e.Appearance.ForeColor = Color.Gray;
        };
    }

    public string Baslik { get; }

    protected abstract VarlikServisi<T> Servis { get; }

    /// <summary>Tablo kolonlarını tanımlar (ilk yüklemede bir kez çağrılır).</summary>
    protected abstract void KolonlariOlustur(GridView tablo);

    /// <summary>Düzenleme formunu gösterir. Kayıt başarıyla kaydedildiyse true döner.</summary>
    protected abstract bool FormuGoster(T? mevcut);

    protected virtual string Etiket(T varlik) => varlik.ToString() ?? "";
    protected virtual bool PasifMi(T varlik) => false;

    protected T? Secili => Tablo.GetFocusedRow() as T;

    /// <summary>Araç çubuğuna düğme ekler; sayaç etiketi hep en sonda kalır.</summary>
    protected SimpleButton Dugme(string metin, string simge, Action islem)
    {
        var d = _aracCubugu.Dugme(metin, simge, islem);
        if (_aracCubugu.Controls.Contains(_sayac)) _aracCubugu.Controls.SetChildIndex(_sayac, _aracCubugu.Controls.Count - 1);
        return d;
    }

    private bool _kolonlarHazir;

    public void Yenile()
    {
        if (!_kolonlarHazir)
        {
            KolonlariOlustur(Tablo);
            _kolonlarHazir = true;
        }

        var seciliId = Secili?.Id;
        UiYardimcilari.Calistir(this, () =>
        {
            var liste = Servis.Listele().ToList();
            Grid.DataSource = liste;
            _sayac.Text = $"{liste.Count} kayıt";
        });
        if (seciliId is int id) Tablo.Odaklan<T>(v => v.Id == id);
    }

    private void Yeni()
    {
        if (FormuGoster(null)) Yenile();
    }

    private void Duzenle()
    {
        if (Secili is not { } secili) { UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir kayıt seçin."); return; }

        // Tablodaki nesneyi değil, veritabanından taze bir kopyayı düzenleriz; vazgeçilirse tablo bozulmaz.
        T? kopya = null;
        if (!UiYardimcilari.Calistir(this, () => kopya = Servis.Getir(secili.Id))) return;
        if (FormuGoster(kopya)) Yenile();
    }

    private void Sil()
    {
        if (Secili is not { } secili) { UiYardimcilari.Bilgi(this, "Lütfen önce tablodan bir kayıt seçin."); return; }
        if (!UiYardimcilari.Onay(this, $"'{Etiket(secili)}' kaydı kalıcı olarak silinsin mi?", "Silme onayı")) return;
        if (UiYardimcilari.Calistir(this, () => Servis.Sil(secili.Id))) Yenile();
    }
}
