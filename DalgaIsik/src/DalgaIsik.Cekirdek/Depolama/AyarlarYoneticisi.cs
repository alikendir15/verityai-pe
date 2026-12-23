using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Depolama;

public sealed record UygulamaAyarlari
{
    public bool TepsiyeKucult { get; init; } = true;
    public bool OtomatikProfilYukle { get; init; } = true;
    public string? AcilisProfili { get; init; }
    public bool AcilistaCalistir { get; init; } = true;
    public bool KlavyeyeUygula { get; init; } = true;
    public int OnizlemeKareHizi { get; init; } = 60;
    public string? SeciliProfil { get; init; }
    public AydinlatmaAyarlari SonDurum { get; init; } = new();
}

/// <summary>Uygulama tercihlerini kullanıcı klasöründe saklar.</summary>
public sealed class AyarlarYoneticisi(string klasor)
{
    private readonly string _yol = Path.Combine(klasor, "ayarlar.json");

    public static string VarsayilanKlasor =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DalgaIsik");

    public UygulamaAyarlari Yukle(out bool bozuk)
    {
        UygulamaAyarlari a = JsonDosyasi.Oku<UygulamaAyarlari>(_yol, out bozuk) ?? new UygulamaAyarlari();
        return a with
        {
            OnizlemeKareHizi = a.OnizlemeKareHizi <= 30 ? 30 : 60,
            SonDurum = (a.SonDurum ?? new AydinlatmaAyarlari()).Dogrula(),
        };
    }

    public void Kaydet(UygulamaAyarlari ayarlar) => JsonDosyasi.Yaz(_yol, ayarlar);
}
