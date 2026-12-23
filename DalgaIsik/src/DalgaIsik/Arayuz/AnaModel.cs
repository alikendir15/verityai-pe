using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Threading;
using DalgaIsik.Cekirdek.Depolama;
using DalgaIsik.Cekirdek.Donanim;
using DalgaIsik.Cekirdek.Modeller;
using DalgaIsik.Cekirdek.Motor;
using DalgaIsik.Sistem;

namespace DalgaIsik.Arayuz;

public enum Sayfa { Ana, Dalga, Profiller, Donanim, Ayarlar, Hakkinda }

public sealed record EfektOgesi(EfektTanimi Tanim, bool KlavyedeCalisir)
{
    public string Rozet => KlavyedeCalisir ? "Klavyede çalışır" : "Yalnızca önizleme";
}

public sealed record YonOgesi(EfektYonu Yon, string Ad);

/// <summary>Arayüz ile motor, donanım ve depolama katmanları arasındaki bağ. Arayüz iş parçacığında kullanılır.</summary>
public sealed class AnaModel : INotifyPropertyChanged, IDisposable
{
    private readonly AyarlarYoneticisi _ayarlarYoneticisi;
    private readonly ProfilYoneticisi _profilYoneticisi;
    private readonly KlavyeKontrol _kontrol = new();
    private readonly DonanimTespit _tespit;
    private readonly DispatcherTimer _kayit = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _olcum = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly CancellationTokenSource _iptal = new();
    private UygulamaAyarlari _uygulama;
    private AydinlatmaAyarlari _isik;
    private IAydinlatmaCihazi? _cihaz;
    private TimeSpan _oncekiIslemci;
    private long _oncekiOlcum;

    public event PropertyChangedEventHandler? PropertyChanged;

    public PerformansYoneticisi Performans { get; } = new() { YazilimlaCizim = System.Windows.Media.RenderCapability.Tier >> 16 == 0 };
    public AnimasyonDongusu Dongu { get; }

    /// <summary>Kullanıcıya gösterilecek ileti (başlık, metin).</summary>
    public event Action<string, string>? IletiVar;

    public AnaModel(string klasor)
    {
        _ayarlarYoneticisi = new AyarlarYoneticisi(klasor);
        _uygulama = _ayarlarYoneticisi.Yukle(out bool ayarBozuk);
        _profilYoneticisi = new ProfilYoneticisi(klasor);
        BaslangicUyarisi = ayarBozuk || _profilYoneticisi.BozukDosyaBulundu
            ? "Kayıtlı ayarların bir bölümü okunamadı ve varsayılanlara dönüldü. Eski dosya \".bozuk\" uzantısıyla saklandı." : null;

        _isik = _uygulama.SonDurum;
        if (_uygulama.OtomatikProfilYukle && _profilYoneticisi.Bul(_uygulama.AcilisProfili) is { } p)
        {
            _isik = p.Ayarlar;
            _uygulama = _uygulama with { SeciliProfil = p.Ad };
        }
        Performans.OnizlemeHizi = _uygulama.OnizlemeKareHizi;
        Dongu = new AnimasyonDongusu(Performans, _isik);
        Dongu.KareHazir += _kontrol.KareGonder;

        var sistem = new WindowsSistemBilgisi();
        const int razer = 0x1532;
        _tespit = new DonanimTespit(sistem,
            [new WindowsAydinlatmaBulucu(), new OpenRgbBulucu(), new RazerChromaBulucu(() => sistem.UreticiVar(razer))]);

        _kontrol.DurumDegisti += (d, i) => Application.Current?.Dispatcher.BeginInvoke(() => DonanimDurumuDegisti(d, i));
        _kontrol.EfektBelirle(_isik.Efekt);
        _kayit.Tick += (_, _) => HemenKaydet();
        _olcum.Tick += (_, _) => Olc();
        EfektleriYenile();
    }

    public string? BaslangicUyarisi { get; }

    public void Baslat()
    {
        Dongu.Baslat();
        Calisiyor = _uygulama.AcilistaCalistir;
        _ = DonanimTaraAsync();
    }

    // ---- Gezinme ----
    private Sayfa _sayfa;
    public Sayfa Sayfa { get => _sayfa; set { _sayfa = value; Bildir(); Bildir(nameof(OnizlemeliSayfa)); } }
    public bool OnizlemeliSayfa => _sayfa is Sayfa.Ana or Sayfa.Dalga;

    // ---- Çalıştırma ----
    private bool _calisiyor;
    public bool Calisiyor
    {
        get => _calisiyor;
        set
        {
            _calisiyor = Dongu.Calisiyor = value;
            KontrolGuncelle();
            Bildir();
            Bildir(nameof(CalismaDurumu));
        }
    }
    public string CalismaDurumu => _calisiyor ? "Işık çalışıyor" : "Işık durduruldu";

    // ---- Işık ayarları ----
    public AydinlatmaAyarlari Isik => _isik;

    private void Uygula(AydinlatmaAyarlari yeni)
    {
        if (yeni == _isik) return;
        _isik = yeni;
        Dongu.Ayarlar = yeni;
        _kontrol.EfektBelirle(yeni.Efekt);
        KaydiErtele();
        Bildir(""); // Işık ayarları birbirine bağlı olduğundan tümü yenilenir.
    }

    public double Parlaklik { get => _isik.Parlaklik; set => Uygula(_isik with { Parlaklik = value }); }
    public double AnimasyonHizi { get => _isik.AnimasyonHizi; set => Uygula(_isik with { AnimasyonHizi = value }); }
    public double EfektGenisligi { get => _isik.EfektGenisligi; set => Uygula(_isik with { EfektGenisligi = value }); }
    public double RenkGecisSuresi { get => _isik.RenkGecisSuresi; set => Uygula(_isik with { RenkGecisSuresi = value }); }
    public bool TusTepkisi { get => _isik.TusTepkisi; set => Uygula(_isik with { TusTepkisi = value }); }
    public double DalgaHizi { get => _isik.DalgaHizi; set => Uygula(_isik with { DalgaHizi = value }); }
    public double DalgaGenisligi { get => _isik.DalgaGenisligi; set => Uygula(_isik with { DalgaGenisligi = value }); }
    public double DalgaParlakligi { get => _isik.DalgaParlakligi; set => Uygula(_isik with { DalgaParlakligi = value }); }
    public double SonmeSuresi { get => _isik.SonmeSuresi; set => Uygula(_isik with { SonmeSuresi = value }); }
    public double YayilmaYogunlugu { get => _isik.YayilmaYogunlugu; set => Uygula(_isik with { YayilmaYogunlugu = value }); }
    public double EnCokDalga { get => _isik.EnCokDalga; set => Uygula(_isik with { EnCokDalga = (int)value }); }
    public Renk DalgaRengi { get => _isik.DalgaRengi; set => Uygula(_isik with { DalgaRengi = value }); }

    public IReadOnlyList<EfektOgesi> Efektler { get; private set; } = [];
    public EfektOgesi? SeciliEfekt
    {
        get => Efektler.FirstOrDefault(e => e.Tanim.Tur == _isik.Efekt);
        set { if (value is not null) Uygula(_isik with { Efekt = value.Tanim.Tur }); }
    }
    public bool RenkSecilebilir => Tanimlar.Bul(_isik.Efekt).RenkSecilebilir;

    public IReadOnlyList<YonOgesi> Yonler { get; } = Tanimlar.Yonler.Select(y => new YonOgesi(y.Yon, y.Ad)).ToList();
    public YonOgesi? SeciliYon
    {
        get => Yonler.First(y => y.Yon == _isik.Yon);
        set { if (value is not null) Uygula(_isik with { Yon = value.Yon }); }
    }
    public bool YonSecilebilir => _isik.Efekt is EfektTuru.DalgaliIsik or EfektTuru.TersDalga or EfektTuru.RenkGecisliDalga
        or EfektTuru.DenizDalgasi or EfektTuru.NeonIsik or EfektTuru.Gokkusagi;

    public IReadOnlyList<DalgaTanimi> Dalgalar => Tanimlar.Dalgalar;
    public DalgaTanimi? SeciliDalga
    {
        get => Dalgalar.First(d => d.Tur == _isik.DalgaTuru);
        set { if (value is not null) Uygula(_isik with { DalgaTuru = value.Tur }); }
    }
    public bool DalgaRengiSecilebilir => Tanimlar.Dalgalar.First(d => d.Tur == _isik.DalgaTuru).RenkSecilebilir;

    // Renk geçişli dalgada iki ana renk seçilebilir.
    private bool _ikinciRenkSecili;
    public bool IkinciRenkVar => _isik.Efekt == EfektTuru.RenkGecisliDalga;
    public bool IkinciRenkSecili { get => _ikinciRenkSecili && IkinciRenkVar; set { _ikinciRenkSecili = value; Bildir(); Bildir(nameof(AktifRenk)); } }
    public Renk AktifRenk
    {
        get => IkinciRenkSecili ? _isik.IkinciRenk : _isik.Renk;
        set => Uygula(IkinciRenkSecili ? _isik with { IkinciRenk = value } : _isik with { Renk = value });
    }

    // ---- Profiller ----
    // Yönetici her değişiklikte yeni liste üretir; değişmediğinde arayüz listeyi yeniden kurmaz.
    public IReadOnlyList<Profil> Profiller => _profilYoneticisi.Profiller;
    public Profil? SeciliProfil
    {
        get => _profilYoneticisi.Bul(_uygulama.SeciliProfil);
        set
        {
            if (value is null || value == SeciliProfil) return;
            _uygulama = _uygulama with { SeciliProfil = value.Ad };
            Uygula(value.Ayarlar);
            KaydiErtele();
            Bildir("");
        }
    }
    public bool ProfilSecili => SeciliProfil is not null;
    public bool ProfilDegisti => SeciliProfil is { } p && p.Ayarlar != _isik;
    public string ProfilDurumu => SeciliProfil is not { } p ? "Profil seçili değil" : ProfilDegisti ? $"{p.Ad} – kaydedilmemiş değişiklik" : p.Ad;

    /// <summary>Profil işlemlerinde hata olursa Türkçe açıklama, başarılıysa boş döner.</summary>
    public string? ProfilEkle(string ad)
    {
        if (_profilYoneticisi.AdHatasi(ad) is { } h) return h;
        return DosyaIslemi(() => _uygulama = _uygulama with { SeciliProfil = _profilYoneticisi.Ekle(ad, _isik).Ad });
    }

    public string? ProfilKaydet() => SeciliProfil is { } p ? DosyaIslemi(() => _profilYoneticisi.Guncelle(p.Ad, _isik)) : "Önce bir profil seçin.";

    public void ProfileDon()
    {
        if (SeciliProfil is { } p) Uygula(p.Ayarlar);
    }

    public string? ProfilAdlandir(string yeniAd)
    {
        if (SeciliProfil is not { } p) return "Önce bir profil seçin.";
        if (_profilYoneticisi.AdHatasi(yeniAd, p.Ad) is { } h) return h;
        return DosyaIslemi(() =>
        {
            _profilYoneticisi.YenidenAdlandir(p.Ad, yeniAd);
            _uygulama = _uygulama with
            {
                SeciliProfil = yeniAd.Trim(),
                AcilisProfili = _uygulama.AcilisProfili == p.Ad ? yeniAd.Trim() : _uygulama.AcilisProfili,
            };
        });
    }

    public string? ProfilSil()
    {
        if (SeciliProfil is not { } p) return "Önce bir profil seçin.";
        return DosyaIslemi(() =>
        {
            _profilYoneticisi.Sil(p.Ad);
            _uygulama = _uygulama with { SeciliProfil = null, AcilisProfili = _uygulama.AcilisProfili == p.Ad ? null : _uygulama.AcilisProfili };
        });
    }

    private string? DosyaIslemi(Action islem)
    {
        try { islem(); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException) { return "Dosyaya yazılamadı: " + h.Message; }
        KaydiErtele();
        Bildir("");
        return null;
    }

    // ---- Uygulama ayarları ----
    private void UygulamaDegistir(UygulamaAyarlari yeni, [CallerMemberName] string ad = "")
    {
        _uygulama = yeni;
        KaydiErtele();
        Bildir(ad);
    }

    public bool TepsiyeKucult { get => _uygulama.TepsiyeKucult; set => UygulamaDegistir(_uygulama with { TepsiyeKucult = value }); }
    public bool AcilistaCalistir { get => _uygulama.AcilistaCalistir; set => UygulamaDegistir(_uygulama with { AcilistaCalistir = value }); }
    public bool OtomatikProfilYukle { get => _uygulama.OtomatikProfilYukle; set => UygulamaDegistir(_uygulama with { OtomatikProfilYukle = value }); }
    public Profil? AcilisProfili
    {
        get => _profilYoneticisi.Bul(_uygulama.AcilisProfili);
        set { if (value is not null) UygulamaDegistir(_uygulama with { AcilisProfili = value.Ad }); }
    }
    public bool AkiciOnizleme
    {
        get => _uygulama.OnizlemeKareHizi == 60;
        set
        {
            UygulamaDegistir(_uygulama with { OnizlemeKareHizi = value ? 60 : 30 });
            Performans.OnizlemeHizi = _uygulama.OnizlemeKareHizi;
        }
    }
    public bool KlavyeyeUygula
    {
        get => _uygulama.KlavyeyeUygula;
        set { UygulamaDegistir(_uygulama with { KlavyeyeUygula = value }); KontrolGuncelle(); EfektleriYenile(); }
    }

    /// <summary>Paket kimliğiyle çalışırken kayıt defteri girdisi arka plan iznini taşımayan kopyayı başlatırdı.</summary>
    public bool WindowsIleBaslatilabilir { get; } = !Yerel.PaketKimligiVar();
    public bool WindowsIleBaslat
    {
        get => WindowsIleBaslatilabilir && BaslangicKaydi.Acik;
        set
        {
            try { BaslangicKaydi.Acik = value; }
            catch (Exception h) when (h is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                IletiVar?.Invoke("Başlangıç ayarı değiştirilemedi", "Windows bu değişikliğe izin vermedi.");
            }
            Bildir();
        }
    }

    // ---- Donanım ----
    private bool _taraniyor;
    private DonanimRaporu? _rapor;
    private KontrolDurumu _donanimDurumu = KontrolDurumu.CihazYok;

    public DonanimRaporu? Rapor => _rapor;
    public bool Taraniyor { get => _taraniyor; private set { _taraniyor = value; Bildir(); Bildir(nameof(TaramaHazir)); } }
    public bool TaramaHazir => !_taraniyor;
    public IReadOnlyList<IAydinlatmaCihazi> Cihazlar { get; private set; } = [];
    public bool CihazVar => Cihazlar.Count > 0;
    public IAydinlatmaCihazi? SeciliCihaz
    {
        get => _cihaz;
        set
        {
            if (value is null && CihazVar) return; // Liste yenilenirken gelen geçici boş seçim
            _cihaz = value;
            KontrolGuncelle();
            EfektleriYenile();
            Bildir("");
        }
    }
    public string CihazOzeti => _cihaz is { } c
        ? $"{Tanimlar.YetenekAdi(c.Yetenek)} · {(c.CokRenkli ? "çok renkli" : "tek renkli")} · {c.LambaSayisi} ışık"
        : "Işığı denetlenebilen klavye bulunamadı";
    public string CihazNotu => _cihaz?.Not ?? "";
    public string TusDalgasiDurumu =>
        _cihaz is null || !_uygulama.KlavyeyeUygula ? "Tuş dalgası şu an yalnızca ekrandaki önizlemede gösterilir."
        : _cihaz.Yetenek == AydinlatmaYetenegi.TusBazli ? "Tuş dalgası klavyenizin ışıklarına da uygulanır."
        : "Klavyenizin ışıkları tuş tuş denetlenemiyor. Tuş dalgası yalnızca önizlemede gösterilir.";
    public string DonanimIletisi { get; private set; } = "Klavye inceleniyor…";
    public bool DonanimCalisiyor => _donanimDurumu == KontrolDurumu.Calisiyor;

    public async Task DonanimTaraAsync()
    {
        if (_taraniyor) return;
        Taraniyor = true;
        try
        {
            _kontrol.CihazSec(null); // Tarama sırasında eski bağlantı bırakılır.
            string? onceki = _cihaz?.Ad;
            _rapor = await _tespit.InceleAsync(_iptal.Token);
            Cihazlar = _rapor.Cihazlar.OrderByDescending(c => c.Yetenek).ThenByDescending(c => c.ArkaPlandaCalisir).ToList();
            _cihaz = Cihazlar.FirstOrDefault(c => c.Ad == onceki) ?? (CihazVar ? Cihazlar[0] : null);
            if (_cihaz is null) DonanimIletisi = "Denetlenebilir klavye yok; yalnızca önizleme çalışıyor.";
            KontrolGuncelle();
            EfektleriYenile();
        }
        catch (OperationCanceledException) { return; }
        finally { Taraniyor = false; }
        Bildir("");
    }

    private void KontrolGuncelle()
    {
        _kontrol.CihazSec(_uygulama.KlavyeyeUygula ? _cihaz : null);
        _kontrol.Calistir(_calisiyor);
    }

    private void DonanimDurumuDegisti(KontrolDurumu durum, string ileti)
    {
        _donanimDurumu = durum;
        DonanimIletisi = durum == KontrolDurumu.CihazYok && _cihaz is not null ? "Klavyeye uygulama ayarlardan kapatıldı." : ileti;
        // Beklerken kare üretilmez; KlavyeKontrol denetim geri gelince son kareyle sürdürür ve üretim yeniden başlar.
        Performans.DonanimEtkin = durum == KontrolDurumu.Calisiyor;
        Bildir(nameof(DonanimIletisi));
        Bildir(nameof(DonanimCalisiyor));
    }

    private void EfektleriYenile()
    {
        IAydinlatmaCihazi? c = _uygulama.KlavyeyeUygula ? _cihaz : null;
        Efektler = Tanimlar.Efektler.Select(e => new EfektOgesi(e, c is not null && e.Destekler(c.Yetenek, c.CokRenkli))).ToList();
        Bildir(nameof(Efektler));
        Bildir(nameof(SeciliEfekt));
        Bildir(nameof(TusDalgasiDurumu));
    }

    // ---- Kaynak kullanımı ----
    public string KaynakBilgisi { get; private set; } = "";

    /// <summary>Ölçüm yalnızca pencere görünürken yapılır.</summary>
    public bool OlcumEtkin
    {
        set
        {
            if (value == _olcum.IsEnabled) return;
            _oncekiOlcum = 0;
            _olcum.IsEnabled = value;
        }
    }

    private void Olc()
    {
        using var s = Process.GetCurrentProcess();
        TimeSpan islemci = s.TotalProcessorTime;
        long simdi = Stopwatch.GetTimestamp();
        if (_oncekiOlcum != 0)
        {
            double yuzde = (islemci - _oncekiIslemci) / Stopwatch.GetElapsedTime(_oncekiOlcum, simdi) / Environment.ProcessorCount * 100;
            KaynakBilgisi = string.Create(CultureInfo.GetCultureInfo("tr-TR"),
                $"İşlemci %{yuzde:0.0}   ·   Bellek {s.PrivateMemorySize64 / 1048576.0:0} MB");
            Bildir(nameof(KaynakBilgisi));
        }
        (_oncekiIslemci, _oncekiOlcum) = (islemci, simdi);
    }

    // ---- Kayıt ----
    private void KaydiErtele()
    {
        // Kaydırıcı sürüklenirken diske sürekli yazılmaz.
        _kayit.Stop();
        _kayit.Start();
    }

    private void HemenKaydet()
    {
        _kayit.Stop();
        try { _ayarlarYoneticisi.Kaydet(_uygulama with { SonDurum = _isik }); }
        catch (Exception h) when (h is IOException or UnauthorizedAccessException)
        {
            IletiVar?.Invoke("Ayarlar kaydedilemedi", "Kullanıcı klasörüne yazılamadı: " + h.Message);
        }
    }

    private void Bildir([CallerMemberName] string? ad = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(ad));

    public void Dispose()
    {
        _iptal.Cancel();
        _olcum.Stop();
        if (_kayit.IsEnabled) HemenKaydet();
        Dongu.Dispose();
        _kontrol.Dispose(); // Klavyeyi kendi aydınlatmasına bırakır.
    }
}
