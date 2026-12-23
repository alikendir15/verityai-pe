using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using DalgaIsik.Cekirdek.Donanim;
using Microsoft.Win32;

namespace DalgaIsik.Sistem;

/// <summary>Bilgisayar modelini ve bağlı klavyeleri yalnızca okur.</summary>
public sealed partial class WindowsSistemBilgisi : ISistemBilgisi
{
    public string BilgisayarAdi
    {
        get
        {
            try
            {
                using RegistryKey? k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
                string ad = $"{k?.GetValue("SystemManufacturer")} {k?.GetValue("SystemProductName")}".Trim();
                if (ad.Length > 0) return ad;
            }
            catch (Exception h) when (h is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
            return "Bilinmeyen bilgisayar";
        }
    }

    public unsafe IReadOnlyList<KlavyeBilgisi> Klavyeler()
    {
        uint boy = (uint)Marshal.SizeOf<Yerel.HamCihazListesi>(), sayi = 0;
        if (Yerel.GetRawInputDeviceList(null, ref sayi, boy) == uint.MaxValue || sayi == 0) return [];
        var liste = new Yerel.HamCihazListesi[sayi];
        uint alinan;
        fixed (Yerel.HamCihazListesi* p = liste) alinan = Yerel.GetRawInputDeviceList(p, ref sayi, boy);
        if (alinan == uint.MaxValue) return [];

        var sonuc = new List<KlavyeBilgisi>();
        foreach (Yerel.HamCihazListesi c in liste.Take((int)alinan).Where(c => c.Tur == Yerel.RIM_TYPEKEYBOARD))
        {
            uint uzunluk = 0;
            Yerel.GetRawInputDeviceInfo(c.Cihaz, Yerel.RIDI_DEVICENAME, null, ref uzunluk);
            if (uzunluk is 0 or > 4096) continue;
            var ad = new char[uzunluk];
            fixed (char* p = ad)
                if (Yerel.GetRawInputDeviceInfo(c.Cihaz, Yerel.RIDI_DEVICENAME, p, ref uzunluk) is 0 or uint.MaxValue) continue;
            string yol = new string(ad).TrimEnd('\0');
            if (yol.Contains("RDP_KBD", StringComparison.OrdinalIgnoreCase)) continue;
            Match m = Kimlik().Match(yol);
            if (m.Success)
            {
                int v = int.Parse(m.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                sonuc.Add(new KlavyeBilgisi($"HID klavye ({m.Groups[1].Value}:{m.Groups[2].Value})".ToUpperInvariant().Replace("KLAVYE", "klavye"), v));
            }
            else if (yol.Contains("ACPI", StringComparison.OrdinalIgnoreCase))
                sonuc.Add(new KlavyeBilgisi("Dahili dizüstü / PS/2 klavyesi", 0));
        }
        return sonuc;
    }

    public bool UreticiVar(int kimlik) => Klavyeler().Any(k => k.UreticiKimligi == kimlik);

    [GeneratedRegex("VID_(?:[0-9A-F]{4})?([0-9A-F]{4}).*?PID_([0-9A-F]{4})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Kimlik();
}
