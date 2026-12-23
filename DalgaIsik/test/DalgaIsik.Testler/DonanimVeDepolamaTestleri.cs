using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using DalgaIsik.Cekirdek.Depolama;
using DalgaIsik.Cekirdek.Donanim;
using DalgaIsik.Cekirdek.Modeller;
using Xunit;

namespace DalgaIsik.Testler;

/// <summary>Protokolü bellekte canlandıran sahte OpenRGB sunucusu. Gerçek donanım testi değildir.</summary>
internal sealed class SahteOpenRgb : IDisposable
{
    private readonly TcpListener _dinleyici = new(IPAddress.Loopback, 0);
    private readonly byte[] _cihaz;
    public ConcurrentQueue<(int Cihaz, uint Paket, byte[] Veri)> Gelen { get; } = new();
    public int Kapi => ((IPEndPoint)_dinleyici.LocalEndpoint).Port;
    public static byte[] KipVerisi { get; } = Kip("Rainbow Wave", 3);

    public SahteOpenRgb(string[] isiklar, int tur = 5)
    {
        _cihaz = CihazVerisi(isiklar, tur);
        _dinleyici.Start();
        _ = Task.Run(async () =>
        {
            while (true)
            {
                TcpClient c;
                try { c = await _dinleyici.AcceptTcpClientAsync(); } catch { return; }
                _ = Task.Run(() => Hizmet(c));
            }
        });
    }

    private void Hizmet(TcpClient c)
    {
        try
        {
            using NetworkStream a = c.GetStream();
            var b = new byte[16];
            while (true)
            {
                a.ReadExactly(b);
                int cihaz = BitConverter.ToInt32(b, 4), boy = BitConverter.ToInt32(b, 12);
                uint paket = BitConverter.ToUInt32(b, 8);
                var veri = new byte[boy];
                a.ReadExactly(veri);
                Gelen.Enqueue((cihaz, paket, veri));
                switch (paket)
                {
                    // Araya bildirim sıkıştırılır: istemci bunu yanıt sanmamalı.
                    case 40: Yolla(a, 40, BitConverter.GetBytes(5u)); break;
                    case 0: Yolla(a, 100, []); Yolla(a, 0, BitConverter.GetBytes(1u)); break;
                    case 1: Yolla(a, 1, _cihaz); break;
                }
            }
        }
        catch { c.Dispose(); }
    }

    private static void Yolla(Stream a, uint paket, byte[] veri)
    {
        var t = new byte[16 + veri.Length];
        "ORGB"u8.CopyTo(t);
        BinaryPrimitives.WriteUInt32LittleEndian(t.AsSpan(8), paket);
        BinaryPrimitives.WriteInt32LittleEndian(t.AsSpan(12), veri.Length);
        veri.CopyTo(t, 16);
        a.Write(t);
    }

    private static void Metin(BinaryWriter w, string s) { byte[] b = Encoding.UTF8.GetBytes(s + "\0"); w.Write((ushort)b.Length); w.Write(b); }

    private static byte[] Kip(string ad, int renk)
    {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        Metin(w, ad);
        for (int i = 0; i < 12; i++) w.Write(i);
        w.Write((ushort)renk);
        for (int i = 0; i < renk; i++) w.Write(0x112233);
        return ms.ToArray();
    }

    // openrgb-python'daki ControllerData.pack düzeniyle (protokol 4) aynıdır.
    private static byte[] CihazVerisi(string[] isiklar, int tur)
    {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        w.Write(0); w.Write(tur);
        foreach (string s in new[] { "Deneme Klavye", "Üretici", "Açıklama", "1.0", "SN", "HID" }) Metin(w, s);
        w.Write((ushort)2); w.Write(1);
        w.Write(Kip("Direct", 0)); w.Write(KipVerisi);
        w.Write((ushort)1);
        Metin(w, "Keyboard"); w.Write(2); w.Write(isiklar.Length); w.Write(isiklar.Length); w.Write(isiklar.Length);
        w.Write((ushort)(8 + isiklar.Length * 4)); w.Write(1); w.Write(isiklar.Length);
        for (int i = 0; i < isiklar.Length; i++) w.Write(i);
        w.Write((ushort)1); Metin(w, "Parça"); w.Write(1); w.Write(0); w.Write(1);
        w.Write((ushort)isiklar.Length);
        foreach (string s in isiklar) { Metin(w, s); w.Write(0); }
        w.Write((ushort)isiklar.Length);
        foreach (string _ in isiklar) w.Write(0);
        byte[] b = ms.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(b, b.Length);
        return b;
    }

    public void Dispose() => _dinleyici.Stop();
}

internal sealed class SahteCihaz(AydinlatmaYetenegi yetenek) : IAydinlatmaCihazi
{
    public ConcurrentQueue<Renk[]> Kareler { get; } = new();
    public volatile int Baslatma, Birakma;
    public volatile bool Hata, Mesgul;
    public string Ad => "Sahte";
    public string Yontem => "Deneme";
    public AydinlatmaYetenegi Yetenek => yetenek;
    public bool CokRenkli => true;
    public int LambaSayisi => 1;
    public bool ArkaPlandaCalisir => true;
    public string Not => "";
    public TimeSpan EnAzAralik => TimeSpan.Zero;
    public void Baslat() => Baslatma++;
    public bool Gonder(ReadOnlySpan<Renk> kare)
    {
        if (Hata) throw new IOException("koptu");
        if (Mesgul) return false;
        Kareler.Enqueue(kare.ToArray());
        return true;
    }
    public void Birak() => Birakma++;
    public void Dispose() { }
}

public class DonanimTestleri
{
    private static void Bekle(Func<bool> kosul) => Assert.True(SpinWait.SpinUntil(kosul, 3000), "zaman aşımı");
    private static Renk[] Dolu(Renk c) { var k = new Renk[KlavyeDuzeni.TusSayisi]; Array.Fill(k, c); return k; }

    [Fact]
    public async Task OpenRgb_BulurYazarVeEskiKipeDoner()
    {
        string[] isiklar = KlavyeDuzeni.Tuslar.Select(t => "Key: " + t.KonumAdi).Append("Logo").ToArray();
        using var s = new SahteOpenRgb(isiklar);
        BulmaSonucu r = await new OpenRgbBulucu(s.Kapi).BulAsync(default);
        IAydinlatmaCihazi c = Assert.Single(r.Cihazlar);
        Assert.Equal(("Deneme Klavye", AydinlatmaYetenegi.TusBazli, 106), (c.Ad, c.Yetenek, c.LambaSayisi));
        Assert.DoesNotContain(s.Gelen, p => p.Paket >= 1000); // tespit cihaza yazmaz

        c.Baslat();
        Renk[] kare = Dolu(Renk.Siyah);
        kare[KlavyeDuzeni.AddanBul("A")] = Renk.Bayttan(1, 2, 3);
        Assert.True(c.Gonder(kare));
        c.Birak();
        Bekle(() => s.Gelen.Any(p => p.Paket == 1101));
        byte[] isik = s.Gelen.First(p => p.Paket == 1050).Veri;
        Assert.Equal(6 + 106 * 4, isik.Length);
        Assert.Equal(isik.Length, BitConverter.ToInt32(isik));
        Assert.Equal(106, BitConverter.ToUInt16(isik, 4));
        int o = 6 + 4 * KlavyeDuzeni.AddanBul("A");
        Assert.Equal(new byte[] { 1, 2, 3, 0 }, isik[o..(o + 4)]);
        byte[] kip = s.Gelen.First(p => p.Paket == 1101).Veri;
        Assert.Equal(1, BitConverter.ToInt32(kip, 4));
        Assert.Equal(SahteOpenRgb.KipVerisi, kip[8..]);
    }

    [Fact]
    public async Task OpenRgb_KlavyeOlmayanCihaziYokSayar()
    {
        using var s = new SahteOpenRgb(["LED"], tur: 2);
        BulmaSonucu r = await new OpenRgbBulucu(s.Kapi).BulAsync(default);
        Assert.True(r.Erisilebilir);
        Assert.Empty(r.Cihazlar);
    }

    [Fact]
    public async Task OpenRgb_KapaliyaCokmez()
    {
        BulmaSonucu r = await new OpenRgbBulucu(1).BulAsync(default);
        Assert.False(r.Erisilebilir);
    }

    [Fact]
    public async Task Chroma_IzgarayiDogruYollar()
    {
        using var gecici = new TcpListener(IPAddress.Loopback, 0);
        gecici.Start(); int kapi = ((IPEndPoint)gecici.LocalEndpoint).Port; gecici.Stop();
        string adres = $"http://localhost:{kapi}/razer/chromasdk";
        using var h = new HttpListener();
        h.Prefixes.Add($"http://localhost:{kapi}/"); h.Start();
        var gelen = new ConcurrentQueue<(string Yontem, string Yol, string Govde)>();
        _ = Task.Run(async () =>
        {
            while (h.IsListening)
            {
                HttpListenerContext c = await h.GetContextAsync();
                Assert.Equal(c.Request.HasEntityBody, c.Request.ContentLength64 > 0);
                gelen.Enqueue((c.Request.HttpMethod, c.Request.Url!.AbsolutePath, new StreamReader(c.Request.InputStream).ReadToEnd()));
                byte[] y = Encoding.UTF8.GetBytes($$"""{"sessionid":1,"uri":"http://localhost:{{kapi}}/oturum"}""");
                c.Response.OutputStream.Write(y); c.Response.Close();
            }
        });
        Assert.Empty((await new RazerChromaBulucu(() => false, adres).BulAsync(default)).Cihazlar);
        IAydinlatmaCihazi cihaz = Assert.Single((await new RazerChromaBulucu(() => true, adres).BulAsync(default)).Cihazlar);
        cihaz.Baslat();
        Renk[] kare = Dolu(Renk.Siyah);
        kare[KlavyeDuzeni.AddanBul("Escape")] = Renk.Bayttan(1, 2, 3);
        Assert.True(cihaz.Gonder(kare));
        cihaz.Birak();
        Assert.Contains(gelen, g => g is ("PUT", "/oturum/keyboard", _) && g.Govde.Contains($"[[0,{1 | 2 << 8 | 3 << 16},0"));
        Assert.Contains(gelen, g => g is ("DELETE", "/oturum", _));
    }

    [Fact]
    public void Esleyici_KisaKlavyeyiGermez()
    {
        // Sayısal bölümü olmayan klavye: milimetre ölçekli, ters Y eksenli, bir lambası isimsiz.
        var l = KlavyeDuzeni.Tuslar.Where(t => t.X < 15)
            .Select(t => new Lamba(t.MerkezX * 19.05f, -t.MerkezY * 19.05f, t.KonumAdi == "L" ? -1 : t.Sira)).ToList();
        int[] e = LambaEsleyici.Esle(l);
        Assert.Contains(KlavyeDuzeni.AddanBul("L"), e);
        Assert.Equal(l.Count, e.Distinct().Count());
        Assert.Equal(AydinlatmaYetenegi.CokBolge, LambaEsleyici.YetenekBelirle(4, 0));
        Assert.Equal(AydinlatmaYetenegi.TekBolge, LambaEsleyici.YetenekBelirle(1, 0));
    }

    [Fact]
    public void Kontrol_BolgeselKlavyeyeTusDalgasiGondermez()
    {
        using var k = new KlavyeKontrol();
        var c = new SahteCihaz(AydinlatmaYetenegi.CokBolge);
        k.CihazSec(c); k.EfektBelirle(EfektTuru.DalgaliIsik); k.Calistir(true);
        k.KareGonder(Dolu(new Renk(1, 0, 0)), Dolu(new Renk(0, 1, 0)));
        Bekle(() => c.Kareler.Any(x => x[0].R == 1));
        Assert.DoesNotContain(c.Kareler, x => x[0].G > 0);
    }

    [Fact]
    public void Kontrol_DesteklenmeyenEfektiGondermezVeBirakir()
    {
        using var k = new KlavyeKontrol();
        var c = new SahteCihaz(AydinlatmaYetenegi.TekBolge);
        KontrolDurumu durum = default;
        k.DurumDegisti += (d, _) => durum = d;
        k.CihazSec(c); k.EfektBelirle(EfektTuru.SabitIsik); k.Calistir(true);
        k.KareGonder(Dolu(new Renk(1, 0, 0)), Dolu(new Renk(1, 0, 0)));
        Bekle(() => durum == KontrolDurumu.Calisiyor);
        k.EfektBelirle(EfektTuru.Gokkusagi);
        Bekle(() => durum == KontrolDurumu.EfektDesteklenmiyor && c.Birakma == 1);
    }

    [Fact]
    public void Kontrol_HataUygulamayiCokertmezYenidenDenenebilir()
    {
        using var k = new KlavyeKontrol();
        var c = new SahteCihaz(AydinlatmaYetenegi.TusBazli) { Hata = true };
        KontrolDurumu durum = default; string ileti = "";
        k.DurumDegisti += (d, i) => (ileti, durum) = (i, d);
        k.EfektBelirle(EfektTuru.SabitIsik); k.Calistir(true);
        k.KareGonder(Dolu(new Renk(1, 0, 0)), Dolu(new Renk(1, 0, 0)));
        k.CihazSec(c);
        Bekle(() => durum == KontrolDurumu.Hata);
        Assert.Contains("bağlantı kesildi", ileti);
        c.Hata = false;
        k.CihazSec(c); // yeni kare gelmeden, son kareyle sürdürür
        Bekle(() => durum == KontrolDurumu.Calisiyor);
        Assert.Equal(1, c.Kareler.First()[0].R);
    }

    [Fact]
    public void Kontrol_MesgulCihaziSonradanYenidenDener()
    {
        using var k = new KlavyeKontrol();
        var c = new SahteCihaz(AydinlatmaYetenegi.TusBazli) { Mesgul = true };
        KontrolDurumu durum = default;
        k.DurumDegisti += (d, _) => durum = d;
        k.EfektBelirle(EfektTuru.SabitIsik); k.CihazSec(c); k.Calistir(true);
        Bekle(() => durum == KontrolDurumu.Bekliyor);
        c.Mesgul = false;
        Bekle(() => durum == KontrolDurumu.Calisiyor);
    }

    private sealed class Patlayan : ICihazBulucu
    {
        public string Yontem => "Patlayan";
        public Task<BulmaSonucu> BulAsync(CancellationToken iptal) => throw new InvalidOperationException();
    }
    private sealed class SahteSistem : ISistemBilgisi
    {
        public string BilgisayarAdi => "PC";
        public IReadOnlyList<KlavyeBilgisi> Klavyeler() => [new("x", 0x1532)];
    }

    [Fact]
    public async Task Tespit_BulucuHatasindaRaporUretir()
    {
        DonanimRaporu r = await new DonanimTespit(new SahteSistem(), [new Patlayan()]).InceleAsync();
        Assert.False(Assert.Single(r.Yontemler).Erisilebilir);
        Assert.NotEmpty(r.Oneriler);
        Assert.StartsWith("Razer", r.Klavyeler[0]);
    }
}

public sealed class DepolamaTestleri : IDisposable
{
    private readonly string _k = Directory.CreateTempSubdirectory("dalga").FullName;
    public void Dispose() => Directory.Delete(_k, true);

    [Fact]
    public void Profil_EkleGuncelleAdlandirSil()
    {
        var y = new ProfilYoneticisi(_k);
        Assert.Equal(6, y.Profiller.Count);
        var a = new AydinlatmaAyarlari { Efekt = EfektTuru.Ates, Renk = Renk.Bayttan(1, 2, 3), Parlaklik = 12 };
        y.Ekle("  Işıltı ", a);
        y = new ProfilYoneticisi(_k);
        Assert.Equal(a, y.Bul("IŞILTI")!.Ayarlar); // Türkçe büyük/küçük harf
        Assert.NotNull(y.AdHatasi("ışıltı"));
        Assert.Throws<ArgumentException>(() => y.Ekle("ışıltı", a));
        y.YenidenAdlandir("Işıltı", "Yeni");
        y.Guncelle("Yeni", a with { Parlaklik = 50 });
        Assert.Equal(50, new ProfilYoneticisi(_k).Bul("Yeni")!.Ayarlar.Parlaklik);
        foreach (Profil p in y.Profiller.ToList()) y.Sil(p.Ad);
        Assert.Empty(new ProfilYoneticisi(_k).Profiller); // silinen hazır profiller geri gelmez
    }

    [Fact]
    public void BozukDosya_YedeklenirVeVarsayilanaDonulur()
    {
        File.WriteAllText(Path.Combine(_k, "ayarlar.json"), "{ bozuk");
        UygulamaAyarlari a = new AyarlarYoneticisi(_k).Yukle(out bool bozuk);
        Assert.True(bozuk);
        Assert.Equal(new UygulamaAyarlari(), a);
        Assert.True(File.Exists(Path.Combine(_k, "ayarlar.json.bozuk")));
    }

    [Fact]
    public void Ayarlar_KaydedilirVeAralikDisiDuzeltilir()
    {
        var y = new AyarlarYoneticisi(_k);
        y.Kaydet(new UygulamaAyarlari { SonDurum = new AydinlatmaAyarlari { Parlaklik = 900, EnCokDalga = 999, SonmeSuresi = -1 } });
        AydinlatmaAyarlari a = y.Yukle(out bool bozuk).SonDurum;
        Assert.False(bozuk);
        Assert.Equal((100d, 32, 0.05), (a.Parlaklik, a.EnCokDalga, a.SonmeSuresi));
    }
}
