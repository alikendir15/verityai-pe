using System.Diagnostics;
using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Donanim;

public enum KontrolDurumu { CihazYok, Durduruldu, Calisiyor, EfektDesteklenmiyor, Bekliyor, Hata }

/// <summary>
/// Üretilen kareleri gerçek klavyeye aktarır. Cihaz çağrılarının tamamı tek iş parçacığında yapılır;
/// yavaş ya da kopan cihaz animasyonu ve arayüzü etkilemez, hatalar durum bilgisine dönüşür.
/// </summary>
public sealed class KlavyeKontrol : IDisposable
{
    private readonly object _kilit = new();
    private readonly AutoResetEvent _isVar = new(false);
    private readonly Thread _is;
    private readonly Renk[] _sonTaban = new Renk[KlavyeDuzeni.TusSayisi];
    private readonly Renk[] _sonBirlesik = new Renk[KlavyeDuzeni.TusSayisi];
    private IAydinlatmaCihazi? _istenen;
    private EfektTuru _efekt;
    private bool _acik, _kareVar, _yenidenDene, _kapan;
    private KontrolDurumu _bildirilenDurum = KontrolDurumu.CihazYok;
    private string _bildirilenIleti = "";

    /// <summary>Arka plan iş parçacığından çağrılır.</summary>
    public event Action<KontrolDurumu, string>? DurumDegisti;

    public KlavyeKontrol()
    {
        _is = new Thread(Dongu) { IsBackground = true, Name = "Dalga Işık donanım", Priority = ThreadPriority.BelowNormal };
        _is.Start();
    }

    /// <summary>Kullanılacak cihazı belirler; boş verilirse yalnızca önizleme çalışır.</summary>
    public void CihazSec(IAydinlatmaCihazi? cihaz) => Degistir(() => { _istenen = cihaz; _yenidenDene = true; });

    public void EfektBelirle(EfektTuru efekt) => Degistir(() => _efekt = efekt);

    public void Calistir(bool acik) => Degistir(() => { _acik = acik; _yenidenDene = true; });

    public void KareGonder(ReadOnlySpan<Renk> taban, ReadOnlySpan<Renk> birlesik)
    {
        lock (_kilit)
        {
            // Gönderilememiş eski kare ezilir: gecikme birikmez. Cihaz sonradan seçilirse son kare hazır bulunur.
            taban.CopyTo(_sonTaban);
            birlesik.CopyTo(_sonBirlesik);
            if (_istenen is null || !_acik) return;
            _kareVar = true;
        }
        _isVar.Set();
    }

    private void Degistir(Action islem)
    {
        lock (_kilit) islem();
        _isVar.Set();
    }

    private void Dongu()
    {
        IAydinlatmaCihazi? etkin = null;
        bool hatali = false;
        long sonGonderim = 0;
        var kare = new Renk[KlavyeDuzeni.TusSayisi];
        var gonderilen = new Renk[KlavyeDuzeni.TusSayisi];
        bool gonderilenGecerli = false;
        bool tekrarBekliyor = false;

        while (true)
        {
            // Cihaz geçici olarak meşgulse seyrek aralıkla yeniden denenir; yoksa süresiz uyunur.
            _isVar.WaitOne(tekrarBekliyor ? 1000 : Timeout.Infinite);
            IAydinlatmaCihazi? istenen;
            bool acik, kareVar;
            EfektTuru efekt;
            lock (_kilit)
            {
                if (_kapan) break;
                (istenen, acik, efekt) = (_istenen, _acik, _efekt);
                if (_yenidenDene) (hatali, _yenidenDene) = (false, false);
                kareVar = _kareVar || tekrarBekliyor;
                _kareVar = false;
                (istenen?.Yetenek == AydinlatmaYetenegi.TusBazli ? _sonBirlesik : _sonTaban).CopyTo(kare, 0);
            }

            bool destekli = istenen is not null && Tanimlar.Bul(efekt).Destekler(istenen.Yetenek, istenen.CokRenkli);
            if (etkin is not null && (etkin != istenen || !acik || !destekli))
            {
                GuvenliBirak(etkin);
                (etkin, tekrarBekliyor) = (null, false);
            }
            if (istenen is null) { Bildir(KontrolDurumu.CihazYok, "Denetlenebilir klavye yok; yalnızca önizleme çalışıyor."); continue; }
            if (!acik) { Bildir(KontrolDurumu.Durduruldu, "Durduruldu; klavye kendi aydınlatmasında."); continue; }
            if (!destekli)
            {
                Bildir(KontrolDurumu.EfektDesteklenmiyor, "Klavyeniz bu efekti desteklemiyor; yalnızca önizleme.");
                continue;
            }
            if (hatali) continue;

            try
            {
                if (etkin is null)
                {
                    istenen.Baslat();
                    etkin = istenen;
                    gonderilenGecerli = false;
                    kareVar = true; // Sabit ışıkta yeni kare gelmez; eldeki kare hemen uygulanır.
                }
                if (!kareVar || gonderilenGecerli && kare.AsSpan().SequenceEqual(gonderilen)) continue;

                TimeSpan kalan = istenen.EnAzAralik - Stopwatch.GetElapsedTime(sonGonderim);
                if (kalan > TimeSpan.Zero) Thread.Sleep(kalan);
                bool uygulandi = etkin.Gonder(kare);
                sonGonderim = Stopwatch.GetTimestamp();
                tekrarBekliyor = !uygulandi;
                gonderilenGecerli = uygulandi;
                if (uygulandi)
                {
                    kare.CopyTo(gonderilen, 0);
                    Bildir(KontrolDurumu.Calisiyor, $"{istenen.Ad} denetleniyor ({istenen.Yontem}).");
                }
                else
                {
                    Bildir(KontrolDurumu.Bekliyor, "Windows, klavye ışığının denetimini şu an bu uygulamaya vermiyor.");
                }
            }
            catch (Exception h)
            {
                Debug.WriteLine(h);
                GuvenliBirak(istenen);
                (etkin, hatali, tekrarBekliyor) = (null, true, false);
                Bildir(KontrolDurumu.Hata, h is DonanimHatasi
                    ? h.Message
                    : $"{istenen.Ad} ile bağlantı kesildi. Donanımı yeniden tarayabilirsiniz.");
            }
        }
        if (etkin is not null) GuvenliBirak(etkin);
    }

    private void Bildir(KontrolDurumu durum, string ileti)
    {
        if (durum == _bildirilenDurum && ileti == _bildirilenIleti) return;
        (_bildirilenDurum, _bildirilenIleti) = (durum, ileti);
        DurumDegisti?.Invoke(durum, ileti);
    }

    private static void GuvenliBirak(IAydinlatmaCihazi cihaz)
    {
        try { cihaz.Birak(); }
        catch (Exception h) { Debug.WriteLine(h); }
    }

    public void Dispose()
    {
        Degistir(() => _kapan = true);
        _is.Join(4000); // Klavyenin önceki ışığına dönmesi için kısa süre tanınır.
    }
}
