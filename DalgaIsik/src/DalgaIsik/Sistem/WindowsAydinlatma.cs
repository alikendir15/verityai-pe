using DalgaIsik.Cekirdek.Donanim;
using DalgaIsik.Cekirdek.Modeller;
using Windows.Devices.Enumeration;
using Windows.Devices.Lights;
using Windows.Foundation.Metadata;
using Windows.System;
using Color = Windows.UI.Color;

namespace DalgaIsik.Sistem;

/// <summary>Windows'un standart aydınlatma arayüzünü (LampArray / Dinamik Aydınlatma) destekleyen klavyeleri bulur.</summary>
public sealed class WindowsAydinlatmaBulucu : ICihazBulucu
{
    public string Yontem => "Windows Dinamik Aydınlatma";

    public async Task<BulmaSonucu> BulAsync(CancellationToken iptal)
    {
        if (!ApiInformation.IsTypePresent("Windows.Devices.Lights.LampArray"))
            return new BulmaSonucu(Yontem, false, "Bu Windows sürümünde bulunmuyor.", []);

        var cihazlar = new List<IAydinlatmaCihazi>();
        foreach (DeviceInformation d in await DeviceInformation.FindAllAsync(LampArray.GetDeviceSelector()).AsTask(iptal))
        {
            // Yalnızca bilgi okunur; renk gönderilmez.
            LampArray? l = await LampArray.FromIdAsync(d.Id).AsTask(iptal);
            if (l is { LampArrayKind: LampArrayKind.Keyboard, LampCount: > 0 })
                cihazlar.Add(new WindowsAydinlatmaCihazi(d.Id, d.Name, l));
        }
        return new BulmaSonucu(Yontem, true, cihazlar.Count > 0
            ? $"{cihazlar.Count} uyumlu klavye bulundu."
            : "Bu standardı destekleyen bir klavye bulunamadı.", cihazlar);
    }
}

public sealed class WindowsAydinlatmaCihazi : IAydinlatmaCihazi
{
    private static readonly bool DenetimBilgisiVar =
        ApiInformation.IsPropertyPresent("Windows.Devices.Lights.LampArray", "IsAvailable");

    private readonly string _kimlik;
    private readonly int[] _esleme, _siralar;
    private readonly bool[] _sabitRenkli;
    private readonly Color[] _renkler;
    private LampArray? _dizi;

    internal WindowsAydinlatmaCihazi(string kimlik, string ad, LampArray l)
    {
        (_kimlik, Ad) = (kimlik, string.IsNullOrWhiteSpace(ad) ? "Klavye" : ad);
        int n = l.LampCount;
        int[] tuslar = TuslariBelirle(l);
        var lambalar = new Lamba[n];
        _sabitRenkli = new bool[n];
        for (int i = 0; i < n; i++)
        {
            LampInfo b = l.GetLampInfo(i);
            lambalar[i] = new Lamba(b.Position.X, b.Position.Y, tuslar[i]);
            _sabitRenkli[i] = b.FixedColor is not null || b.RedLevelCount <= 1 && b.GreenLevelCount <= 1 && b.BlueLevelCount <= 1;
        }
        _siralar = Enumerable.Range(0, n).ToArray();
        _renkler = new Color[n];
        _esleme = LambaEsleyici.Esle(lambalar);
        CokRenkli = _sabitRenkli.Count(s => !s) > n / 2;
        Yetenek = LambaEsleyici.YetenekBelirle(n, tuslar.Count(t => t >= 0));
        EnAzAralik = TimeSpan.FromMilliseconds(Math.Clamp(l.MinUpdateInterval.TotalMilliseconds, 16, 500));
    }

    public string Ad { get; }
    public string Yontem => "Windows Dinamik Aydınlatma";
    public AydinlatmaYetenegi Yetenek { get; }
    public bool CokRenkli { get; }
    public int LambaSayisi => _renkler.Length;
    public bool ArkaPlandaCalisir => Yerel.PaketKimligiVar();
    public TimeSpan EnAzAralik { get; }

    public string Not => ArkaPlandaCalisir
        ? "Arka planda çalışması için Windows Ayarları › Kişiselleştirme › Dinamik Aydınlatma › Arka plan ışık denetimi listesinde Dalga Işık en üstte olmalıdır."
        : "Windows bu yöntemde yalnızca Dalga Işık penceresi öndeyken denetim verir. Oyun sırasında kullanım için kurulum klasöründeki arka plan izni belgesine bakın.";

    public void Baslat()
    {
        if (_dizi is not null) return;
        _dizi = Task.Run(async () => await LampArray.FromIdAsync(_kimlik)).GetAwaiter().GetResult();
        if (_dizi is null || _dizi.LampCount != _renkler.Length)
        {
            _dizi = null;
            throw new DonanimHatasi("Klavye artık bağlı değil. Donanımı yeniden tarayın.");
        }
    }

    public bool Gonder(ReadOnlySpan<Renk> kare)
    {
        if (_dizi is null) return false;
        if (!_dizi.IsConnected) throw new DonanimHatasi($"{Ad} bağlantısı kesildi. Donanımı yeniden tarayın.");
        if (DenetimBilgisiVar && !_dizi.IsAvailable) return false;
        for (int i = 0; i < _renkler.Length; i++)
        {
            Renk c = kare[_esleme[i]];
            if (_sabitRenkli[i])
            {
                byte p = new Renk(c.EnBuyuk, 0, 0).KirmiziBayt; // rengi değişmeyen lambada yalnızca parlaklık
                _renkler[i] = Color.FromArgb(255, p, p, p);
            }
            else _renkler[i] = Color.FromArgb(255, c.KirmiziBayt, c.YesilBayt, c.MaviBayt);
        }
        _dizi.SetColorsForIndices(_renkler, _siralar);
        return true;
    }

    public void Birak()
    {
        if (_dizi is null) return;
        _dizi = null;
        // LampArray'in kapatma yöntemi yoktur; Windows denetimi, nesne serbest kalınca klavyeye geri verir.
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    public void Dispose() => Birak();

    /// <summary>
    /// Lambaların hangi tuşa ait olduğunu bulur. Noktalama tuşlarının sanal kodu klavye diline göre
    /// değiştiğinden sorulmaz; onlar komşularının konumundan çıkarılır.
    /// </summary>
    private static int[] TuslariBelirle(LampArray l)
    {
        var sonuc = new int[l.LampCount];
        Array.Fill(sonuc, -1);
        if (!l.SupportsVirtualKeys) return sonuc;
        foreach (Tus t in KlavyeDuzeni.Tuslar)
        {
            VirtualKey vk = SanalTus(t);
            if (vk == VirtualKey.None) continue;
            int[] adaylar = l.GetIndicesForKey(vk).Where(i => i >= 0 && i < sonuc.Length && sonuc[i] < 0)
                .OrderBy(i => l.GetLampInfo(i).Position.X).ToArray();
            if (adaylar.Length == 0) continue;
            // İki Enter aynı sanal kodu paylaşır: soldaki ana, sağdaki sayısal bölüme aittir.
            if (t.KonumAdi == "Enter" && adaylar.Length > 1) adaylar = adaylar[..^1];
            foreach (int i in adaylar) sonuc[i] = t.Sira;
        }
        return sonuc;
    }

    private static VirtualKey SanalTus(Tus t)
    {
        if (t.KonumAdi.StartsWith("Number Pad ", StringComparison.Ordinal))
            return t.KonumAdi[11..] switch
            {
                "/" => VirtualKey.Divide, "*" => VirtualKey.Multiply, "-" => VirtualKey.Subtract, "+" => VirtualKey.Add,
                "." => VirtualKey.Decimal, "Enter" => VirtualKey.Enter,
                string s => VirtualKey.NumberPad0 + (s[0] - '0'),
            };
        switch (t.KonumAdi)
        {
            case "Num Lock": return VirtualKey.NumberKeyLock;
            case "Pause/Break": return VirtualKey.Pause;
            case "Print Screen": return VirtualKey.Snapshot;
        }
        const uint taramadanSanalaGenis = 3;
        uint vk = Yerel.MapVirtualKey((uint)t.Tarama, taramadanSanalaGenis);
        bool dileBagli = vk is >= 0xBA and <= 0xE2; // VK_OEM_*
        return dileBagli ? VirtualKey.None : (VirtualKey)vk;
    }
}
