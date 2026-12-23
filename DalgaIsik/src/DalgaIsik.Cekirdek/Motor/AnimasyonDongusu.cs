using System.Collections.Concurrent;
using System.Diagnostics;
using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Motor;

public delegate void KareIsleyici(ReadOnlySpan<Renk> taban, ReadOnlySpan<Renk> birlesik);

/// <summary>
/// Işık motorunu düşük öncelikli tek bir iş parçacığında çalıştırır.
/// Görüntü değişmiyorsa (sabit ışık, durdurulmuş animasyon, gizli pencere) süresiz uyur.
/// </summary>
public sealed class AnimasyonDongusu : IDisposable
{
    private readonly IsikMotoru _motor = new();
    private readonly PerformansYoneticisi _performans;
    private readonly KareZamanlayici _zamanlayici = new();
    private readonly ConcurrentQueue<int> _basislar = new();
    private readonly Thread _is;
    private volatile AydinlatmaAyarlari _ayarlar;
    private volatile bool _calisiyor;
    private volatile bool _kapan;

    /// <summary>Her karede animasyon iş parçacığından çağrılır.</summary>
    public event KareIsleyici? KareHazir;

    public AnimasyonDongusu(PerformansYoneticisi performans, AydinlatmaAyarlari ayarlar)
    {
        _performans = performans;
        _ayarlar = ayarlar;
        _performans.Degisti += _zamanlayici.Uyandir;
        _is = new Thread(Dongu) { IsBackground = true, Name = "Dalga Işık animasyon", Priority = ThreadPriority.BelowNormal };
    }

    public void Baslat() => _is.Start();

    public bool Calisiyor
    {
        get => _calisiyor;
        set { _calisiyor = value; _zamanlayici.Uyandir(); }
    }

    public AydinlatmaAyarlari Ayarlar
    {
        get => _ayarlar;
        set { _ayarlar = value; _zamanlayici.Uyandir(); }
    }

    public void TusaBasildi(int tusSirasi)
    {
        // Döngü uyurken biriken basışlar sonradan topluca oynatılmasın.
        if (!_calisiyor || !_ayarlar.TusTepkisi || _performans.HedefKareHizi == 0 || _basislar.Count > 64) return;
        _basislar.Enqueue(tusSirasi);
        _zamanlayici.Uyandir();
    }

    private void Dongu()
    {
        var taban = new Renk[KlavyeDuzeni.TusSayisi];
        var birlesik = new Renk[KlavyeDuzeni.TusSayisi];
        long oncekiKare = Stopwatch.GetTimestamp();
        bool isikAcik = false;

        while (!_kapan)
        {
            int hiz = _performans.HedefKareHizi;
            if (hiz == 0)
            {
                _basislar.Clear();
                _zamanlayici.Bekle(null);
                oncekiKare = Stopwatch.GetTimestamp();
                continue;
            }

            if (!_calisiyor)
            {
                if (isikAcik)
                {
                    isikAcik = false;
                    _motor.Karart();
                }
                // Pencere yeniden göründüğünde de önizleme güncel kalsın diye karanlık kare yinelenir.
                Array.Clear(taban);
                Array.Clear(birlesik);
                Yayinla(taban, birlesik);
                _basislar.Clear();
                _zamanlayici.Bekle(null);
                oncekiKare = Stopwatch.GetTimestamp();
                continue;
            }

            isikAcik = true;
            long simdi = Stopwatch.GetTimestamp();
            // Uzun duraklamadan sonra animasyon ileri sıçramasın.
            float gecen = Math.Min((float)Stopwatch.GetElapsedTime(oncekiKare, simdi).TotalSeconds, 0.1f);
            oncekiKare = simdi;

            _motor.AyarlariUygula(_ayarlar);
            while (_basislar.TryDequeue(out int tus)) _motor.TusaBasildi(tus);
            bool hareketli = _motor.KareUret(gecen, taban, birlesik);
            Yayinla(taban, birlesik);

            if (!hareketli)
            {
                _zamanlayici.Bekle(null);
                // Yeni dalga ya da geçiş, uykuda geçen süre kadar ilerlemiş başlamasın.
                oncekiKare = Stopwatch.GetTimestamp();
                continue;
            }

            TimeSpan aralik = TimeSpan.FromSeconds(1.0 / hiz);
            // Tuş basışı bekleyişi erken bitirebilir: tepki gecikmez, geçen süre gerçek zamandan ölçülür.
            _zamanlayici.Bekle(aralik - Stopwatch.GetElapsedTime(simdi));
        }
    }

    private void Yayinla(Renk[] taban, Renk[] birlesik)
    {
        try { KareHazir?.Invoke(taban, birlesik); }
        catch (Exception h) { Debug.WriteLine(h); } // Tek karelik hata animasyonu durdurmamalı.
    }

    public void Dispose()
    {
        _performans.Degisti -= _zamanlayici.Uyandir;
        _kapan = true;
        _zamanlayici.Uyandir();
        if (_is.IsAlive && !_is.Join(2000)) return; // Yaşayan iş parçacığının tutamacı kapatılmaz.
        _zamanlayici.Dispose();
    }
}
