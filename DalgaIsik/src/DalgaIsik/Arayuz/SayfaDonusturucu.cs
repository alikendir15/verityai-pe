using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DalgaIsik.Arayuz;

/// <summary>Etkin sayfayı menü seçimine (bool) veya görünürlüğe çevirir; parametre sayfa adıdır.</summary>
public sealed class SayfaDonusturucu : IValueConverter
{
    public object Convert(object deger, Type hedef, object parametre, CultureInfo k)
    {
        bool ayni = deger.ToString() == (string)parametre;
        return hedef == typeof(Visibility) ? ayni ? Visibility.Visible : Visibility.Collapsed : ayni;
    }

    public object ConvertBack(object deger, Type hedef, object parametre, CultureInfo k) =>
        deger is true ? Enum.Parse<Sayfa>((string)parametre) : Binding.DoNothing;
}

/// <summary>Doğruyu yanlışa çevirir (iki seçenekli düğmeler için).</summary>
public sealed class TersDonusturucu : IValueConverter
{
    public object Convert(object deger, Type hedef, object parametre, CultureInfo k) => deger is not true;
    public object ConvertBack(object deger, Type hedef, object parametre, CultureInfo k) => deger is not true;
}

/// <summary>Koşul yanlışken gösterir.</summary>
public sealed class TersGorunurluk : IValueConverter
{
    public object Convert(object deger, Type hedef, object parametre, CultureInfo k) => deger is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object deger, Type hedef, object parametre, CultureInfo k) => Binding.DoNothing;
}
