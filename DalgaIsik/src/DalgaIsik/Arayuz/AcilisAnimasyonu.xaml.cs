using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace DalgaIsik.Arayuz;

/// <summary>Pencere açılırken içeriğin üstünde bir kez oynayan, tıklanınca atlanan açılış animasyonu.</summary>
public partial class AcilisAnimasyonu : UserControl
{
    private Storyboard? _oynayan;

    public AcilisAnimasyonu() => InitializeComponent();

    /// <summary>Windows'ta animasyonlar kapalı olsa da oynatır (yalnızca duman testi için).</summary>
    internal bool Zorla { get; set; }

    /// <summary>Pencere gösterilmeden hemen önce çağrılır.</summary>
    public void Oynat()
    {
        if (!Zorla && !SystemParameters.ClientAreaAnimation) return;
        Visibility = Visibility.Visible;
        // Süre, pencere ilk kez çizildikten sonra başlar; yoksa yavaş açılışta animasyon görünmeden biterdi.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (Visibility == Visibility.Visible) Baslat();
        });
    }

    /// <summary>Animasyonu verilen anda dondurur (duman testi).</summary>
    internal void Dondur(int milisaniye)
    {
        Visibility = Visibility.Visible;
        // Duraklatma sonraki çizimde işlenir; yeniden başlatmak yerine duraklatılmış oynatma ileri sarılır.
        Storyboard s = _oynayan ?? Baslat();
        s.Pause(this);
        s.SeekAlignedToLastTick(this, TimeSpan.FromMilliseconds(milisaniye), TimeSeekOrigin.BeginTime);
    }

    private Storyboard Baslat()
    {
        // Durdurulan animasyon da gecikmeli "Completed" üretir. Her oynatma ayrı kopya olduğu için eskisi yenisini kapatamaz.
        Storyboard s = ((Storyboard)Resources["Acilis"]).Clone();
        s.Completed += (_, _) => { if (_oynayan == s) Bitir(); };
        _oynayan?.Remove(this);
        _oynayan = s;
        s.Begin(this, isControllable: true);
        return s;
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        e.Handled = true;
        Bitir();
    }

    private void Bitir()
    {
        Visibility = Visibility.Collapsed;
        Storyboard? s = _oynayan;
        _oynayan = null;
        s?.Remove(this); // Arkada çalışan saat kalmaz.
    }
}
