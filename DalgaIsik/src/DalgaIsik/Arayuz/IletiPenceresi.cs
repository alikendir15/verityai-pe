using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DalgaIsik.Arayuz;

/// <summary>
/// Türkçe düğmeli ileti kutusu. Windows'un kendi kutusu düğmeleri işletim sistemi dilinde gösterdiği için kullanılmaz.
/// </summary>
internal static class IletiPenceresi
{
    public static void Bilgi(Window? sahip, string baslik, string ileti) => Goster(sahip, baslik, ileti, "Tamam", null);

    public static bool Onayla(Window? sahip, string baslik, string ileti, string evet) => Goster(sahip, baslik, ileti, evet, "Vazgeç");

    private static bool Goster(Window? sahip, string baslik, string ileti, string evet, string? hayir)
    {
        var p = new Window
        {
            Title = baslik, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
            SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            Foreground = (Brush)Application.Current.Resources["Yazi"], FontFamily = (FontFamily)Application.Current.Resources["YaziTipi"],
            WindowStartupLocation = sahip is { IsVisible: true } ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
        };
        if (sahip is { IsVisible: true }) p.Owner = sahip;

        var dugmeler = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
        if (hayir is not null) dugmeler.Children.Add(new Button { Content = hayir, IsCancel = true, MinWidth = 90, Margin = new Thickness(0, 0, 8, 0) });
        var onay = new Button { Content = evet, IsDefault = true, IsCancel = hayir is null, MinWidth = 90, Style = (Style)Application.Current.Resources["AnaDugme"] };
        onay.Click += (_, _) => p.DialogResult = true;
        dugmeler.Children.Add(onay);

        p.Content = new Border
        {
            Background = (Brush)Application.Current.Resources["Panel"], BorderBrush = (Brush)Application.Current.Resources["Cizgi"],
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(24), Width = 400,
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = baslik, FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) },
                    new TextBlock { Text = ileti, TextWrapping = TextWrapping.Wrap, LineHeight = 20 },
                    dugmeler,
                },
            },
        };
        return p.ShowDialog() == true;
    }
}
