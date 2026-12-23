namespace DalgaIsik.Cekirdek.Donanim;

public sealed record KlavyeBilgisi(string Ad, int UreticiKimligi);

/// <summary>Donanımla ilgili, yalnızca okunan sistem bilgileri.</summary>
public interface ISistemBilgisi
{
    string BilgisayarAdi { get; }
    IReadOnlyList<KlavyeBilgisi> Klavyeler();
}

/// <summary>
/// Klavyeyi güvenli yollarla inceler: hiçbir aşamada cihaza yazmaz, sürücü yüklemez,
/// EC/BIOS/ACPI alanlarına dokunmaz.
/// </summary>
public sealed class DonanimTespit(ISistemBilgisi sistem, IReadOnlyList<ICihazBulucu> bulucular)
{
    private static readonly Dictionary<int, string> Ureticiler = new()
    {
        [0x046D] = "Logitech", [0x1532] = "Razer", [0x1B1C] = "Corsair", [0x1038] = "SteelSeries",
        [0x0B05] = "ASUS", [0x0951] = "HyperX", [0x03F0] = "HP / HyperX", [0x048D] = "ITE (dizüstü aydınlatma denetleyicisi)",
        [0x1462] = "MSI", [0x17EF] = "Lenovo", [0x413C] = "Dell", [0x045E] = "Microsoft", [0x3434] = "Keychron",
        [0x258A] = "Sinowealth tabanlı", [0x0C45] = "Sonix tabanlı", [0x05AC] = "Apple",
    };

    public static string UreticiAdi(int kimlik) => Ureticiler.GetValueOrDefault(kimlik, "Bilinmeyen üretici");

    public async Task<DonanimRaporu> InceleAsync(CancellationToken iptal = default)
    {
        BulmaSonucu[] sonuclar = await Task.WhenAll(bulucular.Select(b => GuvenliBul(b, iptal)));
        IReadOnlyList<KlavyeBilgisi> klavyeler;
        try { klavyeler = sistem.Klavyeler(); }
        catch (Exception) { klavyeler = []; } // Liste yalnızca bilgilendirme amaçlıdır.

        var oneriler = new List<string>();
        if (sonuclar.All(s => s.Cihazlar.Count == 0))
        {
            oneriler.Add("Klavyenizin ışığı, belgelenmiş ve güvenli bir arayüzle denetlenemiyor. Bütün efektler ekrandaki önizlemede çalışmaya devam eder.");
            oneriler.Add("Klavyeniz OpenRGB'nin desteklediği modeller arasındaysa OpenRGB'yi kurup SDK sunucusunu başlatın, ardından yeniden tarayın.");
            oneriler.Add("Windows 11'de Ayarlar › Kişiselleştirme › Dinamik Aydınlatma bölümünde klavyeniz görünüyorsa oradaki aydınlatmayı açın.");
            oneriler.Add("Yalnızca Fn tuşuyla açılıp kapanan tek renk dizüstü ışıkları genellikle üreticinin kapalı yazılımıyla yönetilir. Dalga Işık, donanıma zarar verebilecek yöntemlerle bunları zorlamaz.");
        }
        return new DonanimRaporu(sistem.BilgisayarAdi,
            klavyeler.Select(k => $"{UreticiAdi(k.UreticiKimligi)} — {k.Ad}").Distinct().ToList(), sonuclar, oneriler);
    }

    private static async Task<BulmaSonucu> GuvenliBul(ICihazBulucu bulucu, CancellationToken iptal)
    {
        try { return await bulucu.BulAsync(iptal); }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested) { throw; }
        catch (Exception h)
        {
            System.Diagnostics.Debug.WriteLine(h);
            return new BulmaSonucu(bulucu.Yontem, false, "İnceleme tamamlanamadı; bu yöntem şu an kullanılamıyor.", []);
        }
    }
}
