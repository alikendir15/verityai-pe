using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Motor;

/// <summary>
/// Seçili efekti, tuş dalgalarını ve geçişleri birleştirerek her tuşun rengini üretir.
/// Saf hesaplama yapar; iş parçacığı ve donanım bilgisi içermez.
/// </summary>
public sealed class IsikMotoru
{
    private static readonly Renk[] DenizPaleti =
        [Renk.Bayttan(0, 8, 60), Renk.Bayttan(0, 50, 190), Renk.Bayttan(0, 130, 230), Renk.Bayttan(20, 225, 215)];
    private static readonly Renk[] AlevPaleti =
        [Renk.Bayttan(40, 0, 0), Renk.Bayttan(190, 10, 0), Renk.Bayttan(255, 80, 0), Renk.Bayttan(255, 160, 10), Renk.Bayttan(255, 225, 90)];
    private static readonly Renk[] KuzeyPaleti =
        [Renk.Bayttan(10, 235, 110), Renk.Bayttan(0, 210, 200), Renk.Bayttan(30, 90, 240), Renk.Bayttan(150, 40, 230)];
    private static readonly Renk[] NeonPaleti =
        [Renk.Bayttan(255, 0, 140), Renk.Bayttan(0, 240, 255), Renk.Bayttan(170, 0, 255), Renk.Bayttan(120, 255, 0), Renk.Bayttan(255, 90, 0)];

    private readonly Renk[] _oncekiTaban = new Renk[KlavyeDuzeni.TusSayisi];
    private readonly Renk[] _gecisBaslangici = new Renk[KlavyeDuzeni.TusSayisi];
    private readonly Renk[] _gecisPaleti = new Renk[4];
    private AydinlatmaAyarlari _ayarlar = new();
    private double _evre; // Hız değişince sıçrama olmasın diye birikimli tutulur.
    private float _gecisSuresi, _gecisGecen;

    public DalgaMotoru Dalgalar { get; } = new();
    public AydinlatmaAyarlari Ayarlar => _ayarlar;

    /// <summary>Yeni ayarları uygular; görünümü değiştiren seçimlerde yumuşak geçiş başlatır.</summary>
    public void AyarlariUygula(AydinlatmaAyarlari yeni)
    {
        AydinlatmaAyarlari eski = _ayarlar;
        if (ReferenceEquals(eski, yeni)) return;
        _ayarlar = yeni;
        if (!yeni.TusTepkisi) Dalgalar.Temizle();
        if (eski.Efekt != yeni.Efekt || eski.Yon != yeni.Yon || eski.Renk != yeni.Renk ||
            eski.IkinciRenk != yeni.IkinciRenk || eski.Parlaklik != yeni.Parlaklik)
            GecisBaslat();
    }

    /// <summary>Geçerli kareden, bundan sonra üretilecek kareye geçişi başlatır.</summary>
    public void GecisBaslat()
    {
        _oncekiTaban.CopyTo(_gecisBaslangici, 0);
        _gecisSuresi = (float)_ayarlar.RenkGecisSuresi;
        _gecisGecen = 0;
    }

    /// <summary>Işıklar kapandığında, sonraki açılışın karanlıktan başlamasını sağlar.</summary>
    public void Karart()
    {
        Dalgalar.Temizle();
        Array.Clear(_oncekiTaban);
        GecisBaslat();
    }

    public void TusaBasildi(int tusSirasi)
    {
        if (_ayarlar.TusTepkisi) Dalgalar.Ekle(tusSirasi, _ayarlar);
    }

    /// <summary>
    /// Bir kare üretir. <paramref name="taban"/> yalnızca efekti, <paramref name="birlesik"/> tuş dalgalarını da içerir.
    /// </summary>
    /// <returns>Görüntü değişmeyi sürdürecekse doğru; yanlışsa yeni kare hesaplamaya gerek yoktur.</returns>
    public bool KareUret(float gecen, Span<Renk> taban, Span<Renk> birlesik)
    {
        AydinlatmaAyarlari a = _ayarlar;
        double hiz = 0.05 + Math.Pow(a.AnimasyonHizi / 100.0, 1.6) * 1.6;
        _evre += gecen * hiz;
        if (_evre > 3600) _evre -= 3600; // kayan nokta hassasiyetini korur

        float parlaklik = (float)a.Parlaklik / 100f;
        EfektHesapla(a, (float)_evre, taban);
        for (int i = 0; i < taban.Length; i++) taban[i] *= parlaklik;

        bool geciste = _gecisGecen < _gecisSuresi;
        if (geciste)
        {
            _gecisGecen += gecen;
            float t = RenkYoneticisi.Yumusat(_gecisGecen / _gecisSuresi);
            for (int i = 0; i < taban.Length; i++) taban[i] = Renk.Karistir(_gecisBaslangici[i], taban[i], t);
        }
        taban.CopyTo(_oncekiTaban);

        taban.CopyTo(birlesik);
        Dalgalar.Uygula(birlesik, a);
        // Yaş, kare üretildikten sonra ilerler: basılan tuş ilk karede tam parlaktır.
        Dalgalar.Ilerlet(gecen, a);

        return a.Efekt != EfektTuru.SabitIsik || geciste || Dalgalar.EtkinDalgaSayisi > 0;
    }

    private void EfektHesapla(AydinlatmaAyarlari a, float evre, Span<Renk> cikti)
    {
        IReadOnlyList<Tus> tuslar = KlavyeDuzeni.Tuslar;
        float g = (float)a.EfektGenisligi / 100f;
        float dalgaBoyu = 0.35f + g * 1.15f;
        // Dar dalgada tepe keskin, geniş dalgada yayvan olur.
        float keskinlik = 3.2f - 2.2f * g;

        switch (a.Efekt)
        {
            case EfektTuru.SabitIsik:
                cikti.Fill(a.Renk);
                return;

            case EfektTuru.NefesAlanIsik:
                float s = MathF.Sin(MathF.PI * evre);
                cikti.Fill(a.Renk * (0.02f + 0.98f * s * s));
                return;

            case EfektTuru.DalgaliIsik:
            case EfektTuru.TersDalga:
                float isaret = a.Efekt == EfektTuru.TersDalga ? -1f : 1f;
                for (int i = 0; i < cikti.Length; i++)
                {
                    float p = Konum(tuslar[i], a.Yon) / dalgaBoyu;
                    cikti[i] = a.Renk * (0.05f + 0.95f * Tepe(p - isaret * evre, keskinlik));
                }
                return;

            case EfektTuru.RenkGecisliDalga:
                _gecisPaleti[0] = a.Renk;
                _gecisPaleti[1] = a.IkinciRenk;
                _gecisPaleti[2] = Renk.Bayttan(20, 120, 255);
                _gecisPaleti[3] = Renk.Bayttan(255, 60, 150);
                for (int i = 0; i < cikti.Length; i++)
                {
                    float p = Konum(tuslar[i], a.Yon) / dalgaBoyu - evre;
                    cikti[i] = RenkYoneticisi.DonguselPalet(_gecisPaleti, p * 0.5f) * (0.55f + 0.45f * Tepe(p * 2f, 1f));
                }
                return;

            case EfektTuru.Gokkusagi:
                for (int i = 0; i < cikti.Length; i++)
                    cikti[i] = RenkYoneticisi.TondanRenge(Konum(tuslar[i], a.Yon) / dalgaBoyu - evre * 0.6f);
                return;

            case EfektTuru.NeonIsik:
                for (int i = 0; i < cikti.Length; i++)
                {
                    float p = Konum(tuslar[i], a.Yon) / dalgaBoyu * 2f + tuslar[i].MerkezY * 0.05f - evre * 1.4f;
                    // Her şerit tek renktir; renk, şeritler arasındaki karanlıkta değişir.
                    int serit = (int)MathF.Floor(p + 0.5f);
                    cikti[i] = NeonPaleti[Mod(serit, NeonPaleti.Length)] * (0.03f + 0.97f * Tepe(p, keskinlik));
                }
                return;

            case EfektTuru.DenizDalgasi:
                for (int i = 0; i < cikti.Length; i++)
                {
                    float p = Konum(tuslar[i], a.Yon) / dalgaBoyu, y = tuslar[i].MerkezY;
                    float v = 0.5f + 0.27f * MathF.Sin(MathF.Tau * (p - evre) + y * 0.45f)
                                   + 0.15f * MathF.Sin(MathF.Tau * (p * 1.9f - evre * 1.3f) - y * 0.8f)
                                   + 0.08f * MathF.Sin(MathF.Tau * (p * 0.6f + evre * 0.5f) + y);
                    cikti[i] = RenkYoneticisi.DogrusalPalet(DenizPaleti, v);
                }
                return;

            case EfektTuru.Ates:
                float alevGenisligi = 1.4f - 0.9f * g;
                for (int i = 0; i < cikti.Length; i++)
                {
                    Tus t = tuslar[i];
                    float yukseklik = 1f - t.MerkezY / KlavyeDuzeni.Yukseklik; // 0: alt satır
                    float n = 0.65f * Gurultu(t.MerkezX * 0.7f * alevGenisligi, t.MerkezY * 0.6f + evre * 5f, evre * 1.5f)
                            + 0.35f * Gurultu(t.MerkezX * 1.7f * alevGenisligi, t.MerkezY * 1.2f + evre * 9f, evre * 3f + 40f);
                    cikti[i] = RenkYoneticisi.DogrusalPalet(AlevPaleti, 0.25f + n * 1.15f - yukseklik * 0.6f);
                }
                return;

            case EfektTuru.KuzeyIsiklari:
                float perde = 0.34f - 0.22f * g;
                for (int i = 0; i < cikti.Length; i++)
                {
                    Tus t = tuslar[i];
                    float kayma = 1.6f * Gurultu(t.MerkezX * 0.15f, evre * 0.8f, 7f);
                    float renk = Gurultu(t.MerkezX * perde * 0.6f + evre * 0.5f, t.MerkezY * 0.12f, evre * 0.35f);
                    float isik = Gurultu(t.MerkezX * perde + kayma - evre * 0.9f, t.MerkezY * 0.18f, evre * 0.7f + 20f);
                    // Gürültü 0,5 çevresinde toplanır; paletin tamamı kullanılsın diye açılır.
                    cikti[i] = RenkYoneticisi.DogrusalPalet(KuzeyPaleti, (renk - 0.5f) * 1.9f + 0.5f)
                             * (0.12f + 0.88f * RenkYoneticisi.Yumusat((isik - 0.2f) * 1.7f));
                }
                return;

            case EfektTuru.RastgeleIsik:
                for (int i = 0; i < cikti.Length; i++)
                {
                    float p = evre * (0.7f + 0.6f * Karma(i, 11, 5)) + 10f * Karma(i, 3, 9);
                    int adim = (int)MathF.Floor(p);
                    float t = RenkYoneticisi.Yumusat((p - adim) * 1.6f);
                    cikti[i] = Renk.Karistir(RenkYoneticisi.TondanRenge(Karma(i, adim, 1), 0.92f),
                                             RenkYoneticisi.TondanRenge(Karma(i, adim + 1, 1), 0.92f), t);
                }
                return;
        }
    }

    /// <summary>Tuşun, ışığın aktığı eksendeki konumu (yatayda klavye boyu = 1).</summary>
    private static float Konum(Tus t, EfektYonu yon) => yon switch
    {
        EfektYonu.SagdanSola => 1f - t.MerkezX / KlavyeDuzeni.Genislik,
        // Dikeyde klavye kısa olduğundan ölçek büyütülür; yoksa dalga fark edilmez.
        EfektYonu.YukaridanAsagi => t.MerkezY / KlavyeDuzeni.Yukseklik * 0.7f,
        EfektYonu.AsagidanYukari => (1f - t.MerkezY / KlavyeDuzeni.Yukseklik) * 0.7f,
        EfektYonu.MerkezdenDisa => MathF.Sqrt(
            Kare(t.MerkezX - KlavyeDuzeni.Genislik / 2) + Kare(t.MerkezY - KlavyeDuzeni.Yukseklik / 2)) / KlavyeDuzeni.Genislik * 1.4f,
        _ => t.MerkezX / KlavyeDuzeni.Genislik,
    };

    private static float Kare(float v) => v * v;

    private static float Tepe(float p, float keskinlik) =>
        MathF.Pow(0.5f + 0.5f * MathF.Cos(MathF.Tau * p), keskinlik);

    private static int Mod(int a, int m) => (a % m + m) % m;

    private static float Karma(int x, int y, int z)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2147483647u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>Üç boyutlu yumuşak değer gürültüsü (0–1).</summary>
    private static float Gurultu(float x, float y, float z)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y), zi = (int)MathF.Floor(z);
        float u = RenkYoneticisi.Yumusat(x - xi), v = RenkYoneticisi.Yumusat(y - yi), w = RenkYoneticisi.Yumusat(z - zi);
        float Katman(int zz)
        {
            float a = Karma(xi, yi, zz), b = Karma(xi + 1, yi, zz), c = Karma(xi, yi + 1, zz), d = Karma(xi + 1, yi + 1, zz);
            float ust = a + (b - a) * u, alt = c + (d - c) * u;
            return ust + (alt - ust) * v;
        }
        float on = Katman(zi);
        return on + (Katman(zi + 1) - on) * w;
    }
}
