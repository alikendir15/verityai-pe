using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace DalgaIsik.Arayuz;

/// <summary>Etiketli, değerini birimiyle gösteren kaydırıcı.</summary>
public partial class AyarKaydirici : UserControl
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private static DependencyProperty Kaydet(string ad, object varsayilan, bool ikiYonlu = false) =>
        DependencyProperty.Register(ad, varsayilan.GetType(), typeof(AyarKaydirici), new FrameworkPropertyMetadata(varsayilan,
            ikiYonlu ? FrameworkPropertyMetadataOptions.BindsTwoWayByDefault : FrameworkPropertyMetadataOptions.None,
            (d, _) => ((AyarKaydirici)d).Yaz()));

    public static readonly DependencyProperty EtiketProperty = Kaydet(nameof(Etiket), "");
    public static readonly DependencyProperty BirimProperty = Kaydet(nameof(Birim), "%");
    public static readonly DependencyProperty EnAzProperty = Kaydet(nameof(EnAz), 1.0);
    public static readonly DependencyProperty EnCokProperty = Kaydet(nameof(EnCok), 100.0);
    public static readonly DependencyProperty AdimProperty = Kaydet(nameof(Adim), 1.0);
    public static readonly DependencyProperty DegerProperty = Kaydet(nameof(Deger), 0.0, ikiYonlu: true);

    public AyarKaydirici() { InitializeComponent(); Yaz(); }

    public string Etiket { get => (string)GetValue(EtiketProperty); set => SetValue(EtiketProperty, value); }
    public string Birim { get => (string)GetValue(BirimProperty); set => SetValue(BirimProperty, value); }
    public double EnAz { get => (double)GetValue(EnAzProperty); set => SetValue(EnAzProperty, value); }
    public double EnCok { get => (double)GetValue(EnCokProperty); set => SetValue(EnCokProperty, value); }
    public double Adim { get => (double)GetValue(AdimProperty); set => SetValue(AdimProperty, value); }
    public double Deger { get => (double)GetValue(DegerProperty); set => SetValue(DegerProperty, value); }

    private void Yaz()
    {
        if (DegerYazisi is null) return;
        string s = Deger.ToString(Adim < 1 ? "0.00" : "0", Turkce);
        DegerYazisi.Text = Birim == "%" ? "%" + s : $"{s} {Birim}".TrimEnd();
    }
}
