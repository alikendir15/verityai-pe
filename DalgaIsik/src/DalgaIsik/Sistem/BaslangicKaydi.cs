using Microsoft.Win32;

namespace DalgaIsik.Sistem;

/// <summary>Windows ile birlikte başlatma kaydı. Yalnızca kullanıcı seçeneği açtığında, yalnızca o kullanıcı için yazılır.</summary>
internal static class BaslangicKaydi
{
    private const string Yol = @"Software\Microsoft\Windows\CurrentVersion\Run", Ad = "DalgaIsik"; // ilk sürümdeki kayıtla uyumlu

    public static bool Acik
    {
        get
        {
            using RegistryKey? k = Registry.CurrentUser.OpenSubKey(Yol);
            return k?.GetValue(Ad) is string;
        }
        set
        {
            using RegistryKey k = Registry.CurrentUser.CreateSubKey(Yol);
            if (value) k.SetValue(Ad, $"\"{Environment.ProcessPath}\" --tepsi");
            else k.DeleteValue(Ad, throwOnMissingValue: false);
        }
    }
}
