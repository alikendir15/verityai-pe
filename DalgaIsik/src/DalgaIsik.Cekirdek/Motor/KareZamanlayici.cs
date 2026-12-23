using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DalgaIsik.Cekirdek.Motor;

/// <summary>
/// Kareler arasında işlemciyi meşgul etmeden bekler. Windows'ta, sistemin genel saat çözünürlüğünü
/// değiştirmeyen (dolayısıyla oyunları ve pili etkilemeyen) yüksek çözünürlüklü zamanlayıcı kullanılır.
/// </summary>
internal sealed partial class KareZamanlayici : IDisposable
{
    private readonly AutoResetEvent _uyandir = new(false);
    private readonly SafeWaitHandle? _tutamac;
    private readonly WaitHandle[]? _beklenenler;

    public KareZamanlayici()
    {
        if (!OperatingSystem.IsWindows()) return;
        const uint yuksekCozunurluk = 0x2, tumErisim = 0x1F0003;
        SafeWaitHandle h = CreateWaitableTimerExW(0, 0, yuksekCozunurluk, tumErisim);
        if (h.IsInvalid) { h.Dispose(); return; } // Windows 10 1803 öncesi: olağan bekleme kullanılır.
        _tutamac = h;
        _beklenenler = [_uyandir, new AutoResetEvent(false) { SafeWaitHandle = h }];
    }

    public void Uyandir() => _uyandir.Set();

    public void Bekle(TimeSpan? sure)
    {
        if (sure is null) { _uyandir.WaitOne(); return; }
        if (sure.Value <= TimeSpan.Zero) return;
        if (_beklenenler is not null)
        {
            long goreli = -sure.Value.Ticks; // eksi değer: göreli süre, 100 ns
            if (SetWaitableTimer(_tutamac!, in goreli, 0, 0, 0, false)) { WaitHandle.WaitAny(_beklenenler); return; }
        }
        _uyandir.WaitOne(sure.Value);
    }

    public void Dispose()
    {
        _uyandir.Dispose();
        _beklenenler?[1].Dispose();
    }

    [LibraryImport("kernel32.dll")]
    private static partial SafeWaitHandle CreateWaitableTimerExW(nint guvenlik, nint ad, uint bayrak, uint erisim);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWaitableTimer(SafeWaitHandle tutamac, in long sure, int donem, nint geriCagri, nint veri,
        [MarshalAs(UnmanagedType.Bool)] bool uykudanUyandir);
}
