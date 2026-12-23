using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DalgaIsik.Arayuz;
using DalgaIsik.Sistem;

namespace DalgaIsik;

public partial class AnaPencere : Window
{
    private readonly AnaModel _model;
    private readonly SistemTepsisi _tepsi;
    private readonly TusAlgilama _tuslar;
    private readonly nint _tutamac;
    private readonly DispatcherTimer _tamEkranDenetimi = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _cikiliyor;

    public int CizilenKare => Onizleme.CizilenKare;
    internal int SonBasilanTus { get; private set; } = -1;

    public AnaPencere(AnaModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;
        MaxHeight = SystemParameters.MaximizedPrimaryScreenHeight;
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);

        // Pencere hiç gösterilmese de (tepside açılış) tuş iletilerini alacak tutamaç gerekir.
        _tutamac = new WindowInteropHelper(this).EnsureHandle();
        _tuslar = new TusAlgilama(HwndSource.FromHwnd(_tutamac)!);
        _tuslar.TusDegisti += TusDegisti;

        using (System.IO.Stream s = Application.GetResourceStream(new Uri("pack://application:,,,/Varliklar/DalgaIsik.ico")).Stream)
            _tepsi = new SistemTepsisi(s, OneGetir, () => _model.Calisiyor = !_model.Calisiyor, Kapat);

        _model.Dongu.KareHazir += (_, birlesik) => { if (_model.Performans.OnizlemeGorunur) Onizleme.KareAl(birlesik); };
        _model.PropertyChanged += ModelDegisti;
        _model.IletiVar += (b, i) => IletiPenceresi.Bilgi(this, b, i);
        Onizleme.TusTiklandi += async sira =>
        {
            Onizleme.TusDurumu(sira, true);
            _model.Dongu.TusaBasildi(sira);
            await Task.Delay(110);
            Onizleme.TusDurumu(sira, false);
        };

        IsVisibleChanged += (_, _) => GorunurlukGuncelle();
        StateChanged += (_, _) =>
        {
            // Çerçevesiz pencere büyütüldüğünde ekran kenarından taşar; taşma payı içeriden verilir.
            Cerceve.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : default;
            GorunurlukGuncelle();
        };
        Activated += (_, _) => GorunurlukGuncelle();
        Deactivated += (_, _) => GorunurlukGuncelle();
        _tamEkranDenetimi.Tick += (_, _) => GorunurlukGuncelle();
    }

    public void Baslat(bool tepside)
    {
        _model.Baslat();
        if (!tepside)
        {
            Acilis.Oynat();
            Show();
        }
        GorunurlukGuncelle();
        if (!tepside && _model.BaslangicUyarisi is { } u) IletiPenceresi.Bilgi(this, "Ayarlar onarıldı", u);
    }

    public void OneGetir()
    {
        if (!IsVisible) Acilis.Oynat();
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    /// <summary>Uygulamayı tamamen kapatır.</summary>
    public void Kapat()
    {
        if (_cikiliyor) return;
        _cikiliyor = true;
        _tamEkranDenetimi.Stop();
        _tuslar.Dispose();
        _tepsi.Dispose();
        Hide();
        _model.Dispose();
        Close();
        Application.Current.Shutdown();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_cikiliyor) return;
        e.Cancel = true;
        if (_model.TepsiyeKucult)
        {
            Hide();
            _tepsi.ArkaPlanBilgisi();
        }
        else Dispatcher.BeginInvoke(Kapat);
    }

    /// <summary>Kimsenin görmediği önizleme için hesaplama ve çizim yapılmaz.</summary>
    private void GorunurlukGuncelle()
    {
        bool acik = IsVisible && WindowState != WindowState.Minimized;
        bool ortulu = acik && !IsActive && Yerel.TamEkranUygulamaOrtuyor(_tutamac);
        bool gorunur = acik && !ortulu;
        _model.Performans.PencereEtkin = IsActive;
        _model.Performans.OnizlemeGorunur = gorunur && _model.OnizlemeliSayfa;
        _model.OlcumEtkin = gorunur;
        _tamEkranDenetimi.IsEnabled = acik && !IsActive;
        TusDinlemeyiGuncelle(gorunur);
    }

    private void TusDinlemeyiGuncelle(bool gorunur) =>
        _tuslar.Etkin = !_cikiliyor && (gorunur || _model.TusTepkisi && _model.Calisiyor);

    private void TusDegisti(int sira, bool basili)
    {
        Onizleme.TusDurumu(sira, basili);
        if (!basili) return;
        SonBasilanTus = sira;
        _model.Dongu.TusaBasildi(sira);
    }

    private void ModelDegisti(object? s, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AnaModel.Sayfa):
                SayfaGecisi();
                GorunurlukGuncelle();
                break;
            case nameof(AnaModel.Calisiyor):
                _tepsi.DurumuGoster(_model.Calisiyor);
                GorunurlukGuncelle();
                break;
            case "":
                GorunurlukGuncelle();
                break;
        }
    }

    private void SayfaGecisi()
    {
        var yumusak = new CubicEase { EasingMode = EasingMode.EaseOut };
        Sayfalar.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        SayfaKaymasi.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = yumusak });
    }

    private void Kucult(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Buyut(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void PencereKapat(object s, RoutedEventArgs e) => Close();
    private void CalistirDurdur(object s, RoutedEventArgs e) => _model.Calisiyor = !_model.Calisiyor;
    private async void Tara(object s, RoutedEventArgs e) => await _model.DonanimTaraAsync();
    private void ProfillereGit(object s, RoutedEventArgs e) => _model.Sayfa = Sayfa.Profiller;

    // ---- Profiller ----
    private void ProfilEkle(object s, RoutedEventArgs e) => SonucGoster(_model.ProfilEkle(ProfilAdi.Text), temizle: true);
    private void ProfilAdlandir(object s, RoutedEventArgs e) => SonucGoster(_model.ProfilAdlandir(ProfilAdi.Text), temizle: true);
    private void ProfilKaydet(object s, RoutedEventArgs e) => SonucGoster(_model.ProfilKaydet());
    private void ProfileDon(object s, RoutedEventArgs e) => _model.ProfileDon();
    private void ProfilSil(object s, RoutedEventArgs e)
    {
        if (_model.SeciliProfil is not { } p) return;
        if (IletiPenceresi.Onayla(this, "Profil silinsin mi?", $"\"{p.Ad}\" kalıcı olarak silinecek.", "Sil")) SonucGoster(_model.ProfilSil());
    }

    private void SonucGoster(string? hata, bool temizle = false)
    {
        if (hata is not null) IletiPenceresi.Bilgi(this, "İşlem yapılamadı", hata);
        else if (temizle) ProfilAdi.Clear();
    }
}
