using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DalgaIsik.Cekirdek.Modeller;
using DalgaIsik.Cekirdek.Motor;

namespace DalgaIsik.Arayuz;

/// <summary>Hazır renkler, ton/doygunluk alanı ve renk kodu ile seçim.</summary>
public partial class RenkSecici : UserControl
{
    private sealed record HazirRenk(string Ad, Renk Renk, Brush Firca);

    public static readonly DependencyProperty RenkProperty = DependencyProperty.Register(nameof(Renk), typeof(Renk), typeof(RenkSecici),
        new FrameworkPropertyMetadata(Renk.Siyah, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, _) => ((RenkSecici)d).DisaridanDegisti()));

    private float _ton, _doygunluk, _deger;
    private bool _iceriden;

    public RenkSecici()
    {
        InitializeComponent();
        Hazirlar.ItemsSource = RenkYoneticisi.HazirRenkler.Select(r => new HazirRenk(r.Ad, r.Renk, new SolidColorBrush(r.Renk.Medya()))).ToList();
        SizeChanged += (_, _) => Ciz();
    }

    public Renk Renk { get => (Renk)GetValue(RenkProperty); set => SetValue(RenkProperty, value); }

    private void DisaridanDegisti()
    {
        if (!_iceriden)
        {
            (float t, float d, float v) = RenkYoneticisi.RenktenTona(Renk);
            // Gri ve siyahta ton tanımsızdır; imleç başa atlamasın.
            if (d > 0) _ton = t;
            (_doygunluk, _deger) = (d, v);
        }
        Ciz();
    }

    private void Uygula()
    {
        _iceriden = true;
        Renk = RenkYoneticisi.TondanRenge(_ton, _doygunluk, _deger);
        _iceriden = false;
        Ciz();
    }

    private void Ciz()
    {
        TonZemini.Color = RenkYoneticisi.TondanRenge(_ton).Medya();
        Ornek.Color = Renk.Medya();
        if (!Kod.IsKeyboardFocused) Kod.Text = Renk.Onaltilik;
        Canvas.SetLeft(Imlec, _doygunluk * Alan.ActualWidth - 7);
        Canvas.SetTop(Imlec, (1 - _deger) * Alan.ActualHeight - 7);
        Canvas.SetLeft(TonImleci, _ton * TonSeridi.ActualWidth - 4);
    }

    private void HazirSec(object s, RoutedEventArgs e) => Renk = ((HazirRenk)((Button)s).DataContext).Renk;

    private void AlanBasildi(object s, MouseButtonEventArgs e) { Alan.CaptureMouse(); AlanUygula(e); }
    private void AlanSurukle(object s, MouseEventArgs e) { if (Alan.IsMouseCaptured) AlanUygula(e); }
    private void TonBasildi(object s, MouseButtonEventArgs e) { TonSeridi.CaptureMouse(); TonUygula(e); }
    private void TonSurukle(object s, MouseEventArgs e) { if (TonSeridi.IsMouseCaptured) TonUygula(e); }
    private void Birak(object s, MouseButtonEventArgs e) => ((UIElement)s).ReleaseMouseCapture();

    private void AlanUygula(MouseEventArgs e)
    {
        Point p = e.GetPosition(Alan);
        _doygunluk = (float)Math.Clamp(p.X / Alan.ActualWidth, 0, 1);
        _deger = (float)Math.Clamp(1 - p.Y / Alan.ActualHeight, 0, 1);
        Uygula();
    }

    private void TonUygula(MouseEventArgs e)
    {
        _ton = (float)Math.Clamp(e.GetPosition(TonSeridi).X / TonSeridi.ActualWidth, 0, 0.9999);
        // Beyaz ya da siyah seçiliyken ton değişikliği görünsün.
        if (_doygunluk < 0.02f) _doygunluk = 1;
        if (_deger < 0.02f) _deger = 1;
        Uygula();
    }

    private void KodTusu(object s, KeyEventArgs e) { if (e.Key == Key.Enter) KodUygula(); }
    private void KodBitti(object s, RoutedEventArgs e) { KodUygula(); Kod.Text = Renk.Onaltilik; }
    private void KodUygula() { if (Renk.OnaltiliktanCoz(Kod.Text, out Renk r)) Renk = r; }
}
