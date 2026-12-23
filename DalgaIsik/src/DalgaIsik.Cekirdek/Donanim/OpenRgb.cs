using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Donanim;

/// <summary>
/// Kullanıcının kendi kurduğu açık kaynaklı OpenRGB yazılımının yerel SDK sunucusunu (127.0.0.1:6742) kullanır.
/// Yalnızca bu bilgisayara bağlanır; internete çıkmaz.
/// </summary>
public sealed class OpenRgbBulucu(int kapi = OpenRgbBaglantisi.VarsayilanKapi) : ICihazBulucu
{
    public string Yontem => "OpenRGB";

    public async Task<BulmaSonucu> BulAsync(CancellationToken iptal)
    {
        try
        {
            return await Task.Run(() =>
            {
                using var b = new OpenRgbBaglantisi(kapi);
                var cihazlar = new List<IAydinlatmaCihazi>();
                int sayi = b.CihazSayisi();
                for (int i = 0; i < sayi; i++)
                {
                    iptal.ThrowIfCancellationRequested();
                    OpenRgbDenetleyici d = b.CihazOku(i);
                    if (d.Klavye && d.Isiklar.Count > 0) cihazlar.Add(new OpenRgbCihazi(kapi, i, d));
                }
                return new BulmaSonucu(Yontem, true, cihazlar.Count > 0
                    ? $"OpenRGB sunucusunda {cihazlar.Count} klavye bulundu."
                    : "OpenRGB çalışıyor ancak desteklediği bir klavye bildirmedi.", cihazlar);
            }, iptal);
        }
        catch (SocketException)
        {
            return new BulmaSonucu(Yontem, false, "OpenRGB sunucusu çalışmıyor (isteğe bağlıdır).", []);
        }
        catch (Exception h) when (h is IOException or DonanimHatasi)
        {
            return new BulmaSonucu(Yontem, false, "OpenRGB yanıt verdi ancak iletişim kurulamadı: " + h.Message, []);
        }
    }
}

public sealed record OpenRgbDenetleyici(string Ad, bool Klavye, IReadOnlyList<string> Isiklar,
    IReadOnlyList<Lamba> Lambalar, int EtkinKip, byte[] EtkinKipVerisi);

/// <summary>OpenRGB SDK ağ protokolünün (sürüm 0–4) gereken alt kümesi.</summary>
public sealed class OpenRgbBaglantisi : IDisposable
{
    public const int VarsayilanKapi = 6742;
    private const uint CihazSayisiPaketi = 0, CihazVerisiPaketi = 1, SurumPaketi = 40, AdPaketi = 50, ListeDegistiPaketi = 100,
        IsikGuncellePaketi = 1050, OzelKipPaketi = 1100, KipGuncellePaketi = 1101;
    private const int BaslikBoyu = 16, EnBuyukPaket = 4 * 1024 * 1024;

    private readonly Socket _soket;
    private readonly uint _surum;

    /// <summary>Sunucu, cihaz listesinin değiştiğini bildirdi; sıra numaraları artık geçersiz olabilir.</summary>
    public bool ListeDegisti { get; private set; }

    public OpenRgbBaglantisi(int kapi)
    {
        _soket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        { NoDelay = true, SendTimeout = 1000, ReceiveTimeout = 1500 };
        try
        {
            if (!_soket.ConnectAsync(IPAddress.Loopback, kapi).Wait(1000)) throw new SocketException((int)SocketError.TimedOut);
            Span<byte> surum = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(surum, 4);
            Yolla(0, SurumPaketi, surum);
            try { _surum = Math.Min(4, BinaryPrimitives.ReadUInt32LittleEndian(Al(SurumPaketi))); }
            catch (SocketException h) when (h.SocketErrorCode == SocketError.TimedOut) { _surum = 0; } // çok eski sunucu
            Yolla(0, AdPaketi, Encoding.UTF8.GetBytes("Dalga Isik\0"));
        }
        catch (AggregateException h) when (h.InnerException is SocketException s) { _soket.Dispose(); throw s; }
        catch { _soket.Dispose(); throw; }
    }

    public int CihazSayisi()
    {
        Yolla(0, CihazSayisiPaketi, []);
        uint sayi = BinaryPrimitives.ReadUInt32LittleEndian(Al(CihazSayisiPaketi));
        ListeDegisti = false; // Liste az önce okundu; daha önceki bildirimler geçersizdir.
        return (int)Math.Min(256, sayi);
    }

    public OpenRgbDenetleyici CihazOku(int sira)
    {
        Span<byte> surum = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(surum, _surum);
        Yolla(sira, CihazVerisiPaketi, surum);
        try { return Coz(Al(CihazVerisiPaketi), _surum); }
        catch (Exception h) when (h is ArgumentOutOfRangeException or OverflowException)
        {
            throw new DonanimHatasi("OpenRGB cihaz bilgisi çözümlenemedi.", h);
        }
    }

    /// <summary>Cihazı, ışıkların doğrudan denetlenebildiği kipe geçirir.</summary>
    public void OzelKipeGec(int sira) => Yolla(sira, OzelKipPaketi, []);

    public void KipGeriYukle(int sira, int kipSirasi, byte[] kipVerisi)
    {
        var veri = new byte[8 + kipVerisi.Length];
        BinaryPrimitives.WriteInt32LittleEndian(veri, veri.Length);
        BinaryPrimitives.WriteInt32LittleEndian(veri.AsSpan(4), kipSirasi);
        kipVerisi.CopyTo(veri, 8);
        Yolla(sira, KipGuncellePaketi, veri);
    }

    public static int IsikPaketiBoyu(int isikSayisi) => BaslikBoyu + 6 + isikSayisi * 4;

    /// <summary>Çağıranın hazırladığı tamponu doldurup tek seferde yollar; bellek ayırmaz.</summary>
    public void IsiklariYolla(int sira, byte[] tampon, int[] esleme, ReadOnlySpan<Renk> kare)
    {
        BasligiYaz(tampon, sira, IsikGuncellePaketi, tampon.Length - BaslikBoyu);
        BinaryPrimitives.WriteInt32LittleEndian(tampon.AsSpan(16), tampon.Length - BaslikBoyu);
        BinaryPrimitives.WriteUInt16LittleEndian(tampon.AsSpan(20), (ushort)esleme.Length);
        for (int i = 0, o = 22; i < esleme.Length; i++, o += 4)
        {
            Renk c = kare[esleme[i]];
            tampon[o] = c.KirmiziBayt;
            tampon[o + 1] = c.YesilBayt;
            tampon[o + 2] = c.MaviBayt;
            tampon[o + 3] = 0;
        }
        // Sunucunun kendiliğinden yolladığı bildirimler birikip bağlantıyı tıkamasın.
        while (_soket.Available >= BaslikBoyu) PaketAl();
        HepsiniYolla(tampon);
    }

    private void Yolla(int cihaz, uint paket, ReadOnlySpan<byte> veri)
    {
        var t = new byte[BaslikBoyu + veri.Length];
        BasligiYaz(t, cihaz, paket, veri.Length);
        veri.CopyTo(t.AsSpan(BaslikBoyu));
        HepsiniYolla(t);
    }

    private static void BasligiYaz(byte[] t, int cihaz, uint paket, int boy)
    {
        "ORGB"u8.CopyTo(t);
        BinaryPrimitives.WriteInt32LittleEndian(t.AsSpan(4), cihaz);
        BinaryPrimitives.WriteUInt32LittleEndian(t.AsSpan(8), paket);
        BinaryPrimitives.WriteInt32LittleEndian(t.AsSpan(12), boy);
    }

    private void HepsiniYolla(ReadOnlySpan<byte> t)
    {
        while (t.Length > 0) t = t[_soket.Send(t)..];
    }

    private byte[] Al(uint beklenen)
    {
        // Araya giren bildirim paketleri atlanır.
        for (int i = 0; i < 16; i++)
        {
            (uint paket, byte[] veri) = PaketAl();
            if (paket != beklenen) continue;
            return veri.Length >= 4 ? veri : throw new DonanimHatasi("OpenRGB eksik yanıt verdi.");
        }
        throw new DonanimHatasi("OpenRGB beklenen yanıtı vermedi.");
    }

    private (uint Paket, byte[] Veri) PaketAl()
    {
        var b = new byte[BaslikBoyu];
        TamOku(b);
        uint paket = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(8));
        int boy = BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(12));
        if (!b.AsSpan(0, 4).SequenceEqual("ORGB"u8) || boy is < 0 or > EnBuyukPaket)
            throw new DonanimHatasi("Kapıdaki yazılım OpenRGB gibi yanıt vermiyor.");
        var veri = new byte[boy];
        TamOku(veri);
        if (paket == ListeDegistiPaketi) ListeDegisti = true;
        return (paket, veri);
    }

    private void TamOku(Span<byte> t)
    {
        while (t.Length > 0)
        {
            int n = _soket.Receive(t);
            if (n == 0) throw new IOException("Bağlantı kapandı.");
            t = t[n..];
        }
    }

    internal static OpenRgbDenetleyici Coz(byte[] veri, uint surum)
    {
        var o = new Okuyucu(veri);
        o.Sayi32(); // toplam boy
        int tur = o.Sayi32();
        string ad = o.Metin();
        if (surum >= 1) o.Metin();                  // üretici
        for (int i = 0; i < 4; i++) o.Metin();      // açıklama, yazılım sürümü, seri no, konum

        int kipSayisi = o.Sayi16(), etkinKip = o.Sayi32();
        byte[] etkinVeri = [];
        for (int k = 0; k < kipSayisi; k++)
        {
            int bas = o.Konum;
            o.Metin();
            // değer, bayrak, hız az/çok, [parlaklık az/çok], renk az/çok, hız, [parlaklık], yön, renk kipi
            o.Atla(4 * (surum >= 3 ? 12 : 9));
            o.Atla(4 * o.Sayi16());
            if (k == etkinKip) etkinVeri = veri[bas..o.Konum];
        }

        var konumlar = new Dictionary<int, (float X, float Y)>();
        int bolgeSayisi = o.Sayi16(), isikBasi = 0;
        for (int b = 0; b < bolgeSayisi; b++)
        {
            o.Metin();
            o.Atla(12); // tür, en az, en çok
            int isik = o.Sayi32();
            if (o.Sayi16() > 0)
            {
                int boy = o.Sayi32(), en = o.Sayi32();
                if (boy < 0 || en < 0 || (long)boy * en > 4096) throw new ArgumentOutOfRangeException(nameof(veri));
                for (int y = 0; y < boy; y++)
                    for (int x = 0; x < en; x++)
                    {
                        int no = o.Sayi32();
                        if (no != -1) konumlar[isikBasi + no] = (x, y);
                    }
            }
            else
            {
                for (int i = 0; i < Math.Min(isik, 1024); i++) konumlar[isikBasi + i] = (i, 0);
            }
            if (surum >= 4)
                for (int s = o.Sayi16(); s > 0; s--) { o.Metin(); o.Atla(12); }
            isikBasi += isik;
        }

        int isikSayisi = o.Sayi16();
        var adlar = new List<string>(isikSayisi);
        var lambalar = new List<Lamba>(isikSayisi);
        for (int i = 0; i < isikSayisi; i++)
        {
            string a = o.Metin();
            o.Atla(4);
            adlar.Add(a);
            (float x, float y) = konumlar.GetValueOrDefault(i, (i, 0));
            lambalar.Add(new Lamba(x, y, a.StartsWith("Key: ", StringComparison.OrdinalIgnoreCase) ? KlavyeDuzeni.AddanBul(a[5..].Trim()) : -1));
        }
        return new OpenRgbDenetleyici(ad, tur == 5, adlar, lambalar, etkinKip, etkinVeri);
    }

    public void Dispose() => _soket.Dispose();

    private ref struct Okuyucu(ReadOnlySpan<byte> v)
    {
        private readonly ReadOnlySpan<byte> _v = v;
        public int Konum { get; private set; }
        private ReadOnlySpan<byte> Al(int n) { ReadOnlySpan<byte> s = _v.Slice(Konum, n); Konum += n; return s; }
        public void Atla(int n) => Al(n);
        public int Sayi32() => BinaryPrimitives.ReadInt32LittleEndian(Al(4));
        public int Sayi16() => BinaryPrimitives.ReadUInt16LittleEndian(Al(2));
        public string Metin() => Encoding.UTF8.GetString(Al(Sayi16())).TrimEnd('\0');
    }
}

public sealed class OpenRgbCihazi : IAydinlatmaCihazi
{
    private readonly int _kapi, _sira;
    private readonly int[] _esleme;
    private readonly byte[] _tampon;
    private OpenRgbBaglantisi? _baglanti;
    private OpenRgbDenetleyici? _oncekiDurum;

    internal OpenRgbCihazi(int kapi, int sira, OpenRgbDenetleyici d)
    {
        (_kapi, _sira, Ad) = (kapi, sira, d.Ad);
        _esleme = LambaEsleyici.Esle(d.Lambalar);
        _tampon = new byte[OpenRgbBaglantisi.IsikPaketiBoyu(_esleme.Length)];
        Yetenek = LambaEsleyici.YetenekBelirle(d.Lambalar.Count, d.Lambalar.Count(l => l.TusSirasi >= 0));
    }

    public string Ad { get; }
    public string Yontem => "OpenRGB";
    public AydinlatmaYetenegi Yetenek { get; }
    public bool CokRenkli => true;
    public int LambaSayisi => _esleme.Length;
    public bool ArkaPlandaCalisir => true;
    public string Not => "OpenRGB'nin açık ve SDK sunucusunun çalışır durumda kalması gerekir.";
    public TimeSpan EnAzAralik => TimeSpan.FromMilliseconds(33);

    public void Baslat()
    {
        if (_baglanti is not null) return;
        var b = new OpenRgbBaglantisi(_kapi);
        try
        {
            OpenRgbDenetleyici d = _sira < b.CihazSayisi() ? b.CihazOku(_sira) : throw Degisti();
            // Liste değiştiyse yanlış cihaza (ör. ekran kartına) yazmamak için kimlik yeniden doğrulanır.
            if (!d.Klavye || d.Ad != Ad || d.Isiklar.Count != _esleme.Length) throw Degisti();
            b.OzelKipeGec(_sira);
            (_baglanti, _oncekiDurum) = (b, d);
        }
        catch { b.Dispose(); throw; }
    }

    private static DonanimHatasi Degisti() => new("OpenRGB cihaz listesi değişti. Donanımı yeniden tarayın.");

    public bool Gonder(ReadOnlySpan<Renk> kare)
    {
        if (_baglanti is null) return false;
        if (_baglanti.ListeDegisti) throw Degisti();
        _baglanti.IsiklariYolla(_sira, _tampon, _esleme, kare);
        return true;
    }

    public void Birak()
    {
        if (_baglanti is null) return;
        try
        {
            if (!_baglanti.ListeDegisti && _oncekiDurum is { EtkinKipVerisi.Length: > 0 } d)
                _baglanti.KipGeriYukle(_sira, d.EtkinKip, d.EtkinKipVerisi);
        }
        catch (Exception h) when (h is SocketException or IOException) { } // Sunucu kapandıysa geri yüklenecek bir şey yok.
        finally
        {
            _baglanti.Dispose();
            _baglanti = null;
        }
    }

    public void Dispose() => Birak();
}
