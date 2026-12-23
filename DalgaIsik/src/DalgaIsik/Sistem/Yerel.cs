using System.Runtime.InteropServices;

namespace DalgaIsik.Sistem;

/// <summary>Kullanılan Windows arayüz bildirimleri.</summary>
internal static partial class Yerel
{
    public const int WM_INPUT = 0x00FF;
    public const uint RID_INPUT = 0x10000003, RIDI_DEVICENAME = 0x20000007, RIM_TYPEKEYBOARD = 1;
    public const uint RIDEV_REMOVE = 0x1, RIDEV_INPUTSINK = 0x100;

    [StructLayout(LayoutKind.Sequential)]
    public struct HamCihaz { public ushort KullanimSayfasi, Kullanim; public uint Bayrak; public nint Pencere; }

    [StructLayout(LayoutKind.Sequential)]
    public struct HamCihazListesi { public nint Cihaz; public uint Tur; }

    [StructLayout(LayoutKind.Sequential)]
    public struct HamKlavyeGirdisi
    {
        public uint Tur, Boy; public nint Cihaz, WParam;
        public ushort Tarama, Bayrak, Ayrilmis, SanalTus; public uint Ileti, EkBilgi;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Dikdortgen { public int Sol, Ust, Sag, Alt; }

    [StructLayout(LayoutKind.Sequential)]
    public struct EkranBilgisi { public int Boy; public Dikdortgen Ekran, Calisma; public uint Bayrak; }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool RegisterRawInputDevices(in HamCihaz cihaz, uint sayi, uint boy);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(uint surec);

    /// <summary>Çağıran sürecin öne geçme hakkını bir sonraki isteyen pencereye tanır (ASFW_ANY).</summary>
    public static void OneGecmeIzniVer() => AllowSetForegroundWindow(uint.MaxValue);

    [LibraryImport("user32.dll")]
    public static partial uint GetRawInputData(nint girdi, uint komut, ref HamKlavyeGirdisi veri, ref uint boy, uint baslikBoyu);

    [LibraryImport("user32.dll")]
    public static unsafe partial uint GetRawInputDeviceList(HamCihazListesi* liste, ref uint sayi, uint boy);

    [LibraryImport("user32.dll", EntryPoint = "GetRawInputDeviceInfoW")]
    public static unsafe partial uint GetRawInputDeviceInfo(nint cihaz, uint komut, char* veri, ref uint boy);

    [LibraryImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    public static partial uint MapVirtualKey(uint kod, uint tur);

    [LibraryImport("user32.dll")]
    public static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    public static partial nint GetShellWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetWindowRect(nint pencere, out Dikdortgen d);

    [LibraryImport("user32.dll")]
    public static partial nint MonitorFromWindow(nint pencere, uint bayrak);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetMonitorInfo(nint ekran, ref EkranBilgisi bilgi);

    [StructLayout(LayoutKind.Sequential)]
    private struct KlavyeGirdisi { public uint Tur; private readonly uint _hizalama; public ushort SanalTus, Tarama; public uint Bayrak, Zaman; public nint Ek; private readonly long _bosluk; }

    [LibraryImport("user32.dll")]
    private static partial uint SendInput(uint sayi, in KlavyeGirdisi girdi, int boy);

    /// <summary>Yalnızca duman testinde kullanılır.</summary>
    public static void TusYolla(ushort tarama, bool basili)
    {
        const uint klavye = 1, birak = 2, taramaKodu = 8;
        var g = new KlavyeGirdisi { Tur = klavye, Tarama = tarama, Bayrak = taramaKodu | (basili ? 0 : birak) };
        _ = SendInput(1, in g, Marshal.SizeOf<KlavyeGirdisi>());
    }

    [LibraryImport("kernel32.dll")]
    public static unsafe partial int GetCurrentPackageFullName(ref uint boy, char* ad);

    [LibraryImport("kernel32.dll")]
    private static partial nint OpenThread(uint erisim, [MarshalAs(UnmanagedType.Bool)] bool devral, uint no);

    [LibraryImport("kernel32.dll")]
    private static partial int GetThreadDescription(nint is_, out nint ad);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint tutamac);

    [LibraryImport("kernel32.dll")]
    private static partial nint LocalFree(nint bellek);

    /// <summary>Yalnızca duman testinde kullanılır.</summary>
    public static string IsParcacigiAdi(uint no)
    {
        const uint sinirliBilgi = 0x0800;
        nint t = OpenThread(sinirliBilgi, false, no);
        if (t == 0) return $"#{no}";
        string? ad = null;
        if (GetThreadDescription(t, out nint p) >= 0) { ad = Marshal.PtrToStringUni(p); LocalFree(p); }
        CloseHandle(t);
        return string.IsNullOrEmpty(ad) ? $"adsız #{no}" : ad;
    }

    /// <summary>Uygulama, Windows'a kayıtlı bir paket kimliğiyle mi çalışıyor?</summary>
    public static unsafe bool PaketKimligiVar()
    {
        const int paketYok = 15700;
        uint boy = 0;
        return GetCurrentPackageFullName(ref boy, null) != paketYok;
    }

    /// <summary>Verilen pencerenin bulunduğu ekranı başka bir uygulama tam ekran kaplıyor mu?</summary>
    public static bool TamEkranUygulamaOrtuyor(nint pencere)
    {
        nint on = GetForegroundWindow();
        if (on == 0 || on == pencere || on == GetShellWindow()) return false;
        nint ekran = MonitorFromWindow(on, 2);
        if (ekran != MonitorFromWindow(pencere, 2) || !GetWindowRect(on, out Dikdortgen p)) return false;
        var b = new EkranBilgisi { Boy = Marshal.SizeOf<EkranBilgisi>() };
        return GetMonitorInfo(ekran, ref b)
            && p.Sol <= b.Ekran.Sol && p.Ust <= b.Ekran.Ust && p.Sag >= b.Ekran.Sag && p.Alt >= b.Ekran.Alt;
    }
}
