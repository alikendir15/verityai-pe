using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using DalgaIsik.Arayuz;
using DalgaIsik.Cekirdek.Depolama;
using DalgaIsik.Sistem;

namespace DalgaIsik;

public partial class App : Application
{
    private const string OrnekAdi = @"Local\DalgaIsik.TekOrnek";
    private Mutex? _tekOrnek;
    private EventWaitHandle? _goster;
    private AnaPencere? _pencere;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo turkce = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = turkce;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = turkce;

        int sinama = Array.IndexOf(e.Args, "--sinama");
        if (sinama >= 0 && sinama + 1 < e.Args.Length)
        {
            Thread.CurrentThread.Name = "arayüz";
            _ = Sinama.CalistirAsync(this, Path.GetFullPath(e.Args[sinama + 1]), e.Args.ElementAtOrDefault(sinama + 2));
            return;
        }

        _tekOrnek = new Mutex(false, OrnekAdi);
        _goster = new EventWaitHandle(false, EventResetMode.AutoReset, OrnekAdi + ".Goster");
        bool ilk;
        try { ilk = _tekOrnek.WaitOne(0); } catch (AbandonedMutexException) { ilk = true; }
        if (!ilk)
        {
            Yerel.OneGecmeIzniVer(); // Kısayol tuşuyla başlatılan bu süreç, öne geçme hakkını açık olana devreder.
            _goster.Set(); // Açık olan pencere öne gelir.
            Shutdown();
            return;
        }

        DispatcherUnhandledException += BeklenmeyenHata;
        try
        {
            _pencere = new AnaPencere(new AnaModel(AyarlarYoneticisi.VarsayilanKlasor));
        }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException)
        {
            IletiPenceresi.Bilgi(null, "Dalgora başlatılamadı", "Ayar klasörüne erişilemedi: " + h.Message);
            Shutdown();
            return;
        }
        ThreadPool.RegisterWaitForSingleObject(_goster, (_, _) => Dispatcher.BeginInvoke(() => _pencere.OneGetir()), null, -1, false);
        _pencere.Baslat(tepside: e.Args.Contains("--tepsi"));
    }

    private void BeklenmeyenHata(object s, DispatcherUnhandledExceptionEventArgs e)
    {
        // Işıklandırma hatası kullanıcının işini bölmemeli: açıklanır ve çalışmaya devam edilir.
        e.Handled = true;
        string kayit = Path.Combine(AyarlarYoneticisi.VarsayilanKlasor, "hata.txt");
        try { File.WriteAllText(kayit, $"{DateTime.Now:G}\n{e.Exception}"); } catch (Exception h) when (h is IOException or UnauthorizedAccessException) { }
        IletiPenceresi.Bilgi(_pencere, "Beklenmeyen bir sorun oluştu", $"Uygulama çalışmayı sürdürüyor. Ayrıntılar şu dosyaya yazıldı:\n{kayit}");
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        _pencere?.Kapat();
    }
}
