using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Motor;

/// <summary>
/// Basılan tuşlardan yayılan dalgaları hesaplar. Dalga cephesi kaynaktan sabit hızla uzaklaşır;
/// cephe bir tuşa ulaşınca tuş aydınlanır, ardından sönme süresine göre kararır.
/// Bellek ayırmaz; yalnızca animasyon iş parçacığından kullanılmalıdır.
/// </summary>
public sealed class DalgaMotoru
{
    private struct Dalga { public float X, Y, Yas, TonKaymasi; public int Kaynak; }

    private static readonly Renk Mavi = Renk.Bayttan(20, 90, 255);
    private static readonly Renk Kirmizi = Renk.Bayttan(255, 20, 20);
    private static readonly Renk MorNeon = Renk.Bayttan(190, 20, 255);
    private static readonly Renk[] BuzPaleti = [Renk.Bayttan(235, 252, 255), Renk.Bayttan(120, 220, 255), Renk.Bayttan(30, 130, 235)];
    private static readonly Renk[] AtesPaleti = [Renk.Bayttan(255, 235, 110), Renk.Bayttan(255, 130, 0), Renk.Bayttan(230, 20, 0)];

    private readonly Dalga[] _dalgalar = new Dalga[AydinlatmaAyarlari.DalgaSiniri];
    private int _sayi;
    private float _sonrakiTon;

    public int EtkinDalgaSayisi => _sayi;

    public void Ekle(int tusSirasi, AydinlatmaAyarlari a)
    {
        if ((uint)tusSirasi >= (uint)KlavyeDuzeni.TusSayisi) return;
        // Sınır doluysa en eski dalga düşer; yeni basış her zaman anında tepki verir.
        while (_sayi >= a.EnCokDalga) Sil(0);
        Tus t = KlavyeDuzeni.Tuslar[tusSirasi];
        _dalgalar[_sayi++] = new Dalga { X = t.MerkezX, Y = t.MerkezY, Kaynak = tusSirasi, TonKaymasi = _sonrakiTon };
        _sonrakiTon = (_sonrakiTon + 0.137f) % 1f;
    }

    public void Temizle() => _sayi = 0;

    /// <summary>Dalgaların yaşını ilerletir ve sönmüş olanları kaldırır.</summary>
    public void Ilerlet(float gecen, AydinlatmaAyarlari a)
    {
        var p = new Olculer(a);
        for (int i = _sayi - 1; i >= 0; i--)
        {
            _dalgalar[i].Yas += gecen;
            if (_dalgalar[i].Yas > p.Omur) Sil(i);
        }
    }

    /// <summary>Etkin dalgaları verilen kareye ekler.</summary>
    public void Uygula(Span<Renk> kare, AydinlatmaAyarlari a)
    {
        if (_sayi == 0) return;
        var p = new Olculer(a);
        IReadOnlyList<Tus> tuslar = KlavyeDuzeni.Tuslar;
        for (int k = 0; k < kare.Length; k++)
        {
            float x = tuslar[k].MerkezX, y = tuslar[k].MerkezY, acik = 1f;
            Renk toplam = Renk.Siyah;
            for (int i = 0; i < _sayi; i++)
            {
                ref readonly Dalga d = ref _dalgalar[i];
                float dx = x - d.X, dy = y - d.Y;
                float uzaklik = d.Kaynak == k ? 0f : MathF.Sqrt(dx * dx + dy * dy);
                float g = Siddet(uzaklik, d.Yas, p);
                if (g < 0.004f) continue;
                toplam += DalgaRengi(uzaklik, d, a) * g;
                acik *= 1f - g;
            }
            if (acik < 1f) kare[k] = (kare[k] * acik + toplam).Sinirla();
        }
    }

    private static float Siddet(float uzaklik, float yas, in Olculer p)
    {
        if (p.YalnizKaynak)
            return uzaklik > 0 ? 0f : p.Parlaklik * MathF.Exp(-yas / p.Sonme);

        // s: cephenin tuşu ne kadar geçtiği. Negatifse cephe henüz ulaşmamıştır.
        float s = p.Hiz * yas - uzaklik;
        float bicim = s < 0
            ? MathF.Exp(-(s * s) / (p.OnKenar * p.OnKenar))
            : MathF.Exp(-MathF.Max(0f, s - p.Genislik) / (p.Hiz * p.Sonme));
        // Kaynak tuş, genişlikten bağımsız olarak ilk karede tam parlaktır.
        return p.Parlaklik * bicim * MathF.Exp(-uzaklik / p.Menzil);
    }

    private static Renk DalgaRengi(float uzaklik, in Dalga d, AydinlatmaAyarlari a)
    {
        switch (a.DalgaTuru)
        {
            case DalgaTuru.Gokkusagi: return RenkYoneticisi.TondanRenge(d.TonKaymasi + uzaklik * 0.07f);
            case DalgaTuru.Mavi: return Mavi;
            case DalgaTuru.Kirmizi: return Kirmizi;
            case DalgaTuru.MorNeon: return MorNeon;
            case DalgaTuru.Ates: return RenkYoneticisi.DogrusalPalet(AtesPaleti, uzaklik * 0.10f + d.Yas * 0.5f);
            case DalgaTuru.BuzMavisi: return RenkYoneticisi.DogrusalPalet(BuzPaleti, uzaklik * 0.12f + d.Yas * 0.3f);
            default: return a.DalgaRengi;
        }
    }

    private void Sil(int i)
    {
        _sayi--;
        Array.Copy(_dalgalar, i + 1, _dalgalar, i, _sayi - i);
    }

    /// <summary>Yüzde olarak verilen kullanıcı ayarlarının fiziksel karşılıkları.</summary>
    private readonly struct Olculer
    {
        public readonly float Hiz, Genislik, OnKenar, Sonme, Parlaklik, Menzil, Omur;
        public readonly bool YalnizKaynak;

        public Olculer(AydinlatmaAyarlari a)
        {
            YalnizKaynak = a.DalgaTuru == DalgaTuru.ParlayipSonen;
            Hiz = 4f + (float)a.DalgaHizi * 0.46f;               // tuş/saniye: 4–50
            Genislik = 0.2f + (float)a.DalgaGenisligi * 0.048f;  // tuş: 0,2–5
            OnKenar = 0.35f + Genislik * 0.25f;
            Sonme = (float)a.SonmeSuresi;
            Parlaklik = (float)a.DalgaParlakligi / 100f;
            float y = (float)a.YayilmaYogunlugu / 100f;
            Menzil = 1.2f + y * y * 40f;
            // Şiddet %0,4'ün altına indiğinde (≈5,5 zaman sabiti) dalga bitmiştir.
            float enUzak = MathF.Min(KlavyeDuzeni.Genislik + 1f, Menzil * 5.5f);
            Omur = YalnizKaynak ? Sonme * 5.5f : (enUzak + Genislik) / Hiz + Sonme * 5.5f;
        }
    }
}
