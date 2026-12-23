using DalgaIsik.Cekirdek.Modeller;
using DalgaIsik.Cekirdek.Motor;
using Xunit;

namespace DalgaIsik.Testler;

public class DuzenTestleri
{
    [Fact]
    public void Duzen_105TusVeCakismasiz()
    {
        Assert.Equal(105, KlavyeDuzeni.TusSayisi);
        Assert.Equal(105, KlavyeDuzeni.Tuslar.Select(t => (t.ChromaSatir, t.ChromaSutun)).Distinct().Count());
        Assert.All(KlavyeDuzeni.Tuslar, t => Assert.True(t.X >= 0 && t.X + t.En <= KlavyeDuzeni.Genislik && t.Y + t.Boy <= KlavyeDuzeni.Yukseklik));
        foreach (Tus a in KlavyeDuzeni.Tuslar)
            foreach (Tus b in KlavyeDuzeni.Tuslar)
            {
                if (a.Sira >= b.Sira) continue;
                bool cakisma = a.X < b.X + b.En - 0.01 && b.X < a.X + a.En - 0.01 && a.Y < b.Y + b.Boy - 0.01 && b.Y < a.Y + a.Boy - 0.01;
                // L biçimli Enter'ın kutusu alt satırdaki komşusunun köşesine biner; gerçek biçim çakışmaz.
                if (cakisma) Assert.True(a.KonumAdi == "Enter" || b.KonumAdi == "Enter", $"{a.Etiket} / {b.Etiket}");
            }
    }

    [Theory]
    [InlineData(0x1E, 0, 0x41, "A", true)]
    [InlineData(0x1E, 1, 0x41, "A", false)]
    [InlineData(0x1A, 0, 0xDB, "[", true)]     // Ğ
    [InlineData(0x1D, 4, 0x13, "Pause/Break", true)]
    [InlineData(0x1C, 2, 0x0D, "Number Pad Enter", true)]
    [InlineData(0x54, 0, 0x2C, "Print Screen", true)]
    public void TaramaKodu_DogruTusaCozulur(int kod, int bayrak, int vk, string ad, bool basildi)
    {
        int sira = TaramaCozucu.Coz((ushort)kod, (ushort)bayrak, (ushort)vk, out bool b);
        Assert.Equal(ad, KlavyeDuzeni.Tuslar[sira].KonumAdi);
        Assert.Equal(basildi, b);
    }

    [Fact]
    public void SahteTaramalar_YokSayilir()
    {
        Assert.Equal(-1, TaramaCozucu.Coz(0x2A, 2, 0x10, out _));
        Assert.Equal(-1, TaramaCozucu.Coz(0x45, 0, 0xFF, out _));
        Assert.Equal(-1, TaramaCozucu.Coz(0x7E, 0, 0x01, out _));
    }

    [Theory]
    [InlineData("Enter (ISO)", "Enter")]
    [InlineData("\\ (ANSI)", "#")]
    [InlineData("\\ (ISO)", "\\ (ISO)")]
    public void OpenRgbAdlari_EkleriyleBulunur(string ad, string beklenen) =>
        Assert.Equal(beklenen, KlavyeDuzeni.Tuslar[KlavyeDuzeni.AddanBul(ad)].KonumAdi);
}

public class MotorTestleri
{
    private readonly Renk[] _taban = new Renk[KlavyeDuzeni.TusSayisi], _birlesik = new Renk[KlavyeDuzeni.TusSayisi];
    private static int Sira(string ad) => KlavyeDuzeni.AddanBul(ad);

    private static IsikMotoru Motor(AydinlatmaAyarlari a)
    {
        var m = new IsikMotoru();
        m.AyarlariUygula(a with { RenkGecisSuresi = 0 });
        return m;
    }

    private static AydinlatmaAyarlari Karanlik => new()
    { Efekt = EfektTuru.SabitIsik, Renk = Renk.Siyah, DalgaTuru = DalgaTuru.Kirmizi, DalgaParlakligi = 100 };

    [Fact]
    public void ButunEfektler_GecerliVeKarariyorUretir()
    {
        foreach (EfektTuru e in Enum.GetValues<EfektTuru>())
            foreach (EfektYonu yon in Enum.GetValues<EfektYonu>())
            {
                IsikMotoru m = Motor(new AydinlatmaAyarlari { Efekt = e, Yon = yon, Parlaklik = 100, AnimasyonHizi = 100 });
                bool parlak = false;
                for (int i = 0; i < 120; i++)
                {
                    m.KareUret(0.033f, _taban, _birlesik);
                    Assert.All(_birlesik, c => Assert.True(c is { R: >= 0 and <= 1.0001f, G: >= 0 and <= 1.0001f, B: >= 0 and <= 1.0001f }, $"{e}: {c}"));
                    parlak |= _birlesik.Any(c => c.EnBuyuk > 0.5f);
                }
                Assert.True(parlak, e.ToString());
            }
    }

    /// <summary>Dalga tepesinin hareket yönünü, kısa süreli kaydırma ile en iyi eşleşmeyi arayarak ölçer.</summary>
    [Theory]
    [InlineData(EfektTuru.DalgaliIsik, EfektYonu.SoldanSaga, 1)]
    [InlineData(EfektTuru.DalgaliIsik, EfektYonu.SagdanSola, -1)]
    [InlineData(EfektTuru.TersDalga, EfektYonu.SoldanSaga, -1)]
    public void Dalga_BeklenenYoneAkar(EfektTuru efekt, EfektYonu yon, int beklenen)
    {
        IsikMotoru m = Motor(new AydinlatmaAyarlari { Efekt = efekt, Yon = yon, Renk = new Renk(1, 1, 1), Parlaklik = 100, AnimasyonHizi = 50, EfektGenisligi = 80 });
        // F1–F12 satırında ağırlık merkezi yerine: artan yamaçta parlaklık, dalga sağa gidiyorsa azalır.
        int f3 = Sira("F3"), f4 = Sira("F4");
        int dogru = 0, toplam = 0;
        m.KareUret(0.01f, _taban, _birlesik);
        for (int i = 0; i < 300; i++)
        {
            float egim = _taban[f4].R - _taban[f3].R, once = _taban[f3].R;
            m.KareUret(0.01f, _taban, _birlesik);
            float degisim = _taban[f3].R - once;
            if (MathF.Abs(egim) < 0.03f || MathF.Abs(degisim) < 0.002f) continue;
            toplam++;
            if (MathF.Sign(degisim) == -MathF.Sign(egim) * beklenen) dogru++;
        }
        Assert.True(toplam > 50);
        Assert.True(dogru > toplam * 0.9, $"{dogru}/{toplam}");
    }

    [Fact]
    public void TusDalgasi_AnindaYanarYayilirVeSoner()
    {
        IsikMotoru m = Motor(Karanlik);
        int a = Sira("A"), d = Sira("D"), l = Sira("L");
        m.TusaBasildi(a);
        m.KareUret(0.016f, _taban, _birlesik);
        Assert.True(_birlesik[a].R > 0.95f, "A ilk karede yanmalı");
        Assert.True(_birlesik[l].R < 0.05f, "L henüz yanmamalı");
        Assert.All(_taban, c => Assert.Equal(0, c.EnBuyuk)); // dalga tabana karışmaz

        var tepe = new Dictionary<int, (float Deger, int Kare)> { [d] = default, [l] = default };
        int kare = 0;
        while (m.KareUret(0.016f, _taban, _birlesik))
        {
            Assert.True(++kare < 1000, "dalga bitmeli");
            foreach (int k in tepe.Keys.ToArray())
                if (_birlesik[k].R > tepe[k].Deger) tepe[k] = (_birlesik[k].R, kare);
        }
        Assert.True(tepe[d].Kare < tepe[l].Kare, "yakındaki tuş önce yanmalı");
        Assert.True(tepe[d].Deger > tepe[l].Deger && tepe[l].Deger > 0.2f);
        m.KareUret(0.016f, _taban, _birlesik);
        Assert.All(_birlesik, c => Assert.True(c.EnBuyuk < 0.01f));
    }

    [Fact]
    public void BirdenCokTus_AyriDalgaOlustururVeSinirKorunur()
    {
        IsikMotoru m = Motor(Karanlik with { EnCokDalga = 3 });
        m.TusaBasildi(Sira("A"));
        m.TusaBasildi(Sira("Number Pad 5"));
        m.KareUret(0.016f, _taban, _birlesik);
        Assert.True(_birlesik[Sira("A")].R > 0.9f && _birlesik[Sira("Number Pad 5")].R > 0.9f);
        for (int i = 0; i < 10; i++) m.TusaBasildi(i);
        Assert.Equal(3, m.Dalgalar.EtkinDalgaSayisi);
    }

    [Fact]
    public void ParlayipSonen_YalnizBasilanTusuYakar()
    {
        IsikMotoru m = Motor(Karanlik with { DalgaTuru = DalgaTuru.ParlayipSonen, DalgaRengi = new Renk(1, 0, 0) });
        m.TusaBasildi(5);
        m.KareUret(0.1f, _taban, _birlesik);
        Assert.Equal(1, _birlesik.Count(c => c.EnBuyuk > 0));
    }

    [Fact]
    public void AyarDegisince_RenkYumusakGecer()
    {
        var m = new IsikMotoru();
        var kirmizi = new AydinlatmaAyarlari { Efekt = EfektTuru.SabitIsik, Renk = new Renk(1, 0, 0), Parlaklik = 100, RenkGecisSuresi = 0 };
        m.AyarlariUygula(kirmizi);
        m.KareUret(0.1f, _taban, _birlesik);
        m.AyarlariUygula(kirmizi with { Renk = new Renk(0, 0, 1), RenkGecisSuresi = 1 });
        for (int i = 0; i < 5; i++) Assert.True(m.KareUret(0.1f, _taban, _birlesik));
        Assert.InRange(_taban[0].R, 0.3f, 0.7f);
        for (int i = 0; i < 7; i++) m.KareUret(0.1f, _taban, _birlesik);
        Assert.Equal(new Renk(0, 0, 1), _taban[0]);
        Assert.False(m.KareUret(0.1f, _taban, _birlesik), "sabit ışıkta döngü uyuyabilmeli");
    }

    [Fact]
    public void KareUretimi_BellekAyirmaz()
    {
        IsikMotoru m = Motor(new AydinlatmaAyarlari { Efekt = EfektTuru.KuzeyIsiklari, DalgaTuru = DalgaTuru.Ates, SonmeSuresi = 3 });
        void Calis() { for (int i = 0; i < 200; i++) { m.TusaBasildi(i % 100); m.KareUret(0.016f, _taban, _birlesik); } }
        Calis();
        long once = GC.GetAllocatedBytesForCurrentThread();
        Calis();
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - once, 0, 1024);
    }

    [Fact]
    public void RenkDonusumu_GidisDonusAyni()
    {
        foreach ((_, Renk r) in RenkYoneticisi.HazirRenkler)
        {
            (float t, float d, float v) = RenkYoneticisi.RenktenTona(r);
            Assert.Equal(r.Onaltilik, RenkYoneticisi.TondanRenge(t, d, v).Onaltilik);
        }
        Assert.False(Renk.OnaltiliktanCoz("#12", out _));
    }
}

public class DonguTestleri
{
    [Fact]
    public void KimseGormuyorsa_KareUretilmez()
    {
        var p = new PerformansYoneticisi();
        int kare = 0;
        using var d = new AnimasyonDongusu(p, new AydinlatmaAyarlari { Efekt = EfektTuru.Gokkusagi }) { Calisiyor = true };
        d.KareHazir += (_, _) => Interlocked.Increment(ref kare);
        d.Baslat();
        Thread.Sleep(200);
        Assert.Equal(0, kare);
        p.OnizlemeGorunur = p.PencereEtkin = true;
        Thread.Sleep(500);
        Assert.InRange(kare, 15, 33);
        p.PencereEtkin = p.OnizlemeGorunur = false;
        Thread.Sleep(100);
        int son = kare;
        Thread.Sleep(200);
        Assert.Equal(son, kare);
    }

    [Fact]
    public void SabitIsikUyur_TusBasisiUyandirir()
    {
        var p = new PerformansYoneticisi { OnizlemeGorunur = true, PencereEtkin = true };
        int kare = 0;
        using var d = new AnimasyonDongusu(p, new AydinlatmaAyarlari { Efekt = EfektTuru.SabitIsik, RenkGecisSuresi = 0 }) { Calisiyor = true };
        d.KareHazir += (_, _) => Interlocked.Increment(ref kare);
        d.Baslat();
        Thread.Sleep(300);
        Assert.InRange(kare, 1, 3);
        d.TusaBasildi(10);
        Thread.Sleep(300);
        Assert.True(kare > 8);
    }
}
