using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using HaliSaha.Core.Enums;

namespace HaliSaha.App.Formlar;

/// <summary>Enum değerlerini Türkçe etiketleriyle DevExpress açılır kutularına bağlar.</summary>
public static class SecenekYardimcisi
{
    public static ImageComboBoxItem[] Ogeler<T>() where T : struct, Enum =>
        EnumEtiket.Secenekler<T>().Select(s => new ImageComboBoxItem(s.Etiket, s.Deger, -1)).ToArray();

    public static ImageComboBoxEdit EnumKutusu<T>(T deger) where T : struct, Enum
    {
        var kutu = new ImageComboBoxEdit();
        kutu.Properties.Items.AddRange(Ogeler<T>());
        kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        kutu.EditValue = deger;
        return kutu;
    }

    public static RepositoryItemImageComboBox EnumDeposu<T>() where T : struct, Enum
    {
        var depo = new RepositoryItemImageComboBox { TextEditStyle = TextEditStyles.DisableTextEditor };
        depo.Items.AddRange(Ogeler<T>());
        return depo;
    }

    public static T Oku<T>(ImageComboBoxEdit kutu) where T : struct, Enum => (T)kutu.EditValue;

    public static SpinEdit ParaKutusu(decimal deger = 0, decimal enBuyuk = 100000)
    {
        var kutu = new SpinEdit { Value = deger };
        kutu.Properties.MinValue = 0;
        kutu.Properties.MaxValue = enBuyuk;
        kutu.Properties.Increment = 50;
        kutu.Properties.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.Numeric;
        kutu.Properties.Mask.EditMask = "c2";
        kutu.Properties.Mask.UseMaskAsDisplayFormat = true;
        return kutu;
    }

    public static SpinEdit TamSayiKutusu(int deger, int en, int enBuyuk)
    {
        var kutu = new SpinEdit { Value = deger };
        kutu.Properties.MinValue = en;
        kutu.Properties.MaxValue = enBuyuk;
        kutu.Properties.IsFloatValue = false;
        kutu.Properties.Mask.EditMask = "N00";
        kutu.Properties.Mask.UseMaskAsDisplayFormat = true;
        return kutu;
    }
}
