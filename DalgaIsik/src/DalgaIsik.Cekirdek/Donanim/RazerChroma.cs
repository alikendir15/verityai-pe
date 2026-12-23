using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text.Json;
using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Donanim;

/// <summary>Razer Synapse ile gelen belgelenmiş Chroma REST arayüzünü (yalnızca bu bilgisayar) kullanır.</summary>
public sealed class RazerChromaBulucu(Func<bool> razerKlavyeVarMi, string adres = RazerChromaCihazi.VarsayilanAdres) : ICihazBulucu
{
    public string Yontem => "Razer Chroma";

    public async Task<BulmaSonucu> BulAsync(CancellationToken iptal)
    {
        // Chroma, bağlı klavye olup olmadığını bildirmez; bu yüzden önce Windows'un klavye listesine bakılır.
        if (!razerKlavyeVarMi())
            return new BulmaSonucu(Yontem, false, "Bağlı bir Razer klavye bulunmadı.", []);
        try
        {
            using HttpClient istemci = RazerChromaCihazi.IstemciOlustur();
            using HttpResponseMessage y = await istemci.GetAsync(adres, iptal);
            if (y.IsSuccessStatusCode)
                return new BulmaSonucu(Yontem, true, "Razer klavye ve Chroma hizmeti bulundu.", [new RazerChromaCihazi(adres)]);
        }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException && !iptal.IsCancellationRequested) { }
        return new BulmaSonucu(Yontem, false,
            "Razer klavye bağlı ancak Chroma hizmeti çalışmıyor. Razer Synapse ve Chroma modülü kurulu olmalıdır.", []);
    }
}

public sealed class RazerChromaCihazi : IAydinlatmaCihazi
{
    public const string VarsayilanAdres = "http://localhost:54235/razer/chromasdk";
    private const int Satir = 6, Sutun = 22;

    private readonly string _adres;
    private readonly int[][] _izgara = Enumerable.Range(0, Satir).Select(_ => new int[Sutun]).ToArray();
    private HttpClient? _istemci;
    private string? _oturum;
    private Timer? _nabiz;

    internal RazerChromaCihazi(string adres) => _adres = adres;

    internal static HttpClient IstemciOlustur() =>
        new(new SocketsHttpHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(1.5) };

    // JsonContent parçalı aktarım kullanır; küçük yerel sunucular için boyu belli gövde gönderilir.
    private static ByteArrayContent Icerik<T>(T veri) =>
        new(JsonSerializer.SerializeToUtf8Bytes(veri)) { Headers = { ContentType = new MediaTypeHeaderValue("application/json") } };

    public string Ad => "Razer Chroma klavye";
    public string Yontem => "Razer Chroma";
    public AydinlatmaYetenegi Yetenek => AydinlatmaYetenegi.TusBazli;
    public bool CokRenkli => true;
    public int LambaSayisi => KlavyeDuzeni.TusSayisi;
    public bool ArkaPlandaCalisir => true;
    public string Not => "Chroma, klavyenin gerçek bölge sayısını bildirmez. Giriş düzeyi Razer klavyeler tuş bazlı efektleri bölge bölge gösterebilir.";
    public TimeSpan EnAzAralik => TimeSpan.FromMilliseconds(33);

    public void Baslat()
    {
        if (_oturum is not null) return;
        HttpClient istemci = IstemciOlustur();
        try
        {
            var bilgi = new
            {
                title = "Dalga Isik",
                description = "Klavye aydinlatma",
                author = new { name = "Ali Kendir", contact = "yerel" },
                device_supported = new[] { "keyboard" },
                category = "application",
            };
            using var istek = new HttpRequestMessage(HttpMethod.Post, _adres) { Content = Icerik(bilgi) };
            using HttpResponseMessage yanit = istemci.Send(istek);
            yanit.EnsureSuccessStatusCode();
            using JsonDocument j = JsonDocument.Parse(yanit.Content.ReadAsStream());
            string? uri = j.RootElement.TryGetProperty("uri", out JsonElement u) ? u.GetString() : null;
            if (!Uri.TryCreate(uri, UriKind.Absolute, out Uri? oturum) || !oturum.IsLoopback)
                throw new DonanimHatasi("Razer Chroma oturumu açılamadı.");
            (_istemci, _oturum) = (istemci, uri!.TrimEnd('/'));
            // Oturum 15 saniye sessizlikte kapanır; sabit ışıkta kare gönderilmediği için nabız gerekir.
            _nabiz = new Timer(_ => Nabiz(istemci, uri), null, 5000, 5000);
        }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or JsonException)
        {
            istemci.Dispose();
            throw new DonanimHatasi("Razer Chroma hizmetine bağlanılamadı.", h);
        }
        catch { istemci.Dispose(); throw; }
    }

    private static void Nabiz(HttpClient istemci, string oturum)
    {
        try { using HttpResponseMessage _ = istemci.Send(new HttpRequestMessage(HttpMethod.Put, oturum.TrimEnd('/') + "/heartbeat")); }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or ObjectDisposedException) { } // Sonraki kare hatayı bildirir.
    }

    public bool Gonder(ReadOnlySpan<Renk> kare)
    {
        if (_istemci is null) return false;
        foreach (Tus t in KlavyeDuzeni.Tuslar)
        {
            Renk c = kare[t.Sira];
            _izgara[t.ChromaSatir][t.ChromaSutun] = c.KirmiziBayt | c.YesilBayt << 8 | c.MaviBayt << 16;
        }
        using var istek = new HttpRequestMessage(HttpMethod.Put, _oturum + "/keyboard")
        { Content = Icerik(new { effect = "CHROMA_CUSTOM", param = _izgara }) };
        using HttpResponseMessage yanit = _istemci.Send(istek);
        yanit.EnsureSuccessStatusCode();
        return true;
    }

    public void Birak()
    {
        if (_istemci is null) return;
        _nabiz?.Dispose();
        try { using HttpResponseMessage _ = _istemci.Send(new HttpRequestMessage(HttpMethod.Delete, _oturum)); }
        catch (Exception h) when (h is HttpRequestException or TaskCanceledException or SocketException) { } // Oturum zaten kapanmış olabilir.
        _istemci.Dispose();
        (_istemci, _oturum, _nabiz) = (null, null, null);
    }

    public void Dispose() => Birak();
}
