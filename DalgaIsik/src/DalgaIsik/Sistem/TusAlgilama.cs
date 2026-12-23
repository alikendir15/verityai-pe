using System.Runtime.InteropServices;
using System.Windows.Interop;
using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Sistem;

/// <summary>
/// Tuş basışlarını Windows Ham Girdi (Raw Input) ile algılar; uygulama arka plandayken de çalışır.
/// Klavye kancası kurmaz, tuşları engellemez ya da geciktirmez. Yalnızca tuşun konumu ışık efekti için
/// anlık kullanılır; hiçbir basış kaydedilmez veya bir yere gönderilmez.
/// </summary>
public sealed class TusAlgilama(HwndSource pencere) : IDisposable
{
    private readonly bool[] _basili = new bool[KlavyeDuzeni.TusSayisi];
    private bool _etkin;

    /// <summary>Tuş sırası ve basılı durumu. Basılı tutma tekrarları bildirilmez.</summary>
    public event Action<int, bool>? TusDegisti;

    public bool Etkin
    {
        get => _etkin;
        set
        {
            if (_etkin == value) return;
            var c = new Yerel.HamCihaz
            {
                KullanimSayfasi = 1, Kullanim = 6,
                Bayrak = value ? Yerel.RIDEV_INPUTSINK : Yerel.RIDEV_REMOVE,
                Pencere = value ? pencere.Handle : 0,
            };
            bool tamam = Yerel.RegisterRawInputDevices(in c, 1, (uint)Marshal.SizeOf<Yerel.HamCihaz>());
            if (value)
            {
                if (!tamam) return;
                pencere.AddHook(Ileti);
            }
            else
            {
                pencere.RemoveHook(Ileti);
                Array.Clear(_basili);
            }
            _etkin = value;
        }
    }

    private nint Ileti(nint hwnd, int ileti, nint w, nint l, ref bool islendi)
    {
        if (ileti != Yerel.WM_INPUT) return 0;
        var g = new Yerel.HamKlavyeGirdisi();
        uint boy = (uint)Marshal.SizeOf<Yerel.HamKlavyeGirdisi>();
        uint baslik = (uint)(8 + 2 * nint.Size);
        uint okunan = Yerel.GetRawInputData(l, Yerel.RID_INPUT, ref g, ref boy, baslik);
        if (okunan is 0 or uint.MaxValue || g.Tur != Yerel.RIM_TYPEKEYBOARD) return 0;

        int sira = TaramaCozucu.Coz(g.Tarama, g.Bayrak, g.SanalTus, out bool basildi);
        if (sira < 0 || _basili[sira] == basildi) return 0;
        _basili[sira] = basildi;
        TusDegisti?.Invoke(sira, basildi);
        return 0;
    }

    public void Dispose() => Etkin = false;
}
