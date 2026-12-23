using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Depolama;

public sealed record Profil(string Ad, AydinlatmaAyarlari Ayarlar);

/// <summary>Kullanıcı profillerini saklar. Hazır profiller ilk açılışta eklenir; onlar da düzenlenip silinebilir.</summary>
public sealed class ProfilYoneticisi
{
    public const int EnUzunAd = 40;
    private static readonly StringComparer AdKarsilastirici =
        StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly string _yol;
    private List<Profil> _profiller;

    public ProfilYoneticisi(string klasor)
    {
        _yol = Path.Combine(klasor, "profiller.json");
        List<Profil>? okunan = JsonDosyasi.Oku<List<Profil>>(_yol, out bool bozuk);
        BozukDosyaBulundu = bozuk;
        _profiller = okunan is null
            ? HazirProfiller()
            : okunan.Where(p => p is { Ad: not null, Ayarlar: not null })
                    .Select(p => new Profil(p.Ad.Trim(), p.Ayarlar.Dogrula()))
                    .Where(p => p.Ad.Length > 0).DistinctBy(p => p.Ad, AdKarsilastirici).ToList();
    }

    public bool BozukDosyaBulundu { get; }
    public IReadOnlyList<Profil> Profiller => _profiller;

    public Profil? Bul(string? ad) => ad is null ? null : _profiller.Find(p => AdKarsilastirici.Equals(p.Ad, ad));

    /// <summary>Ad geçersizse Türkçe açıklama, geçerliyse boş döner.</summary>
    public string? AdHatasi(string? ad, string? mevcutAd = null)
    {
        ad = ad?.Trim() ?? "";
        if (ad.Length == 0) return "Profil adı boş bırakılamaz.";
        if (ad.Length > EnUzunAd) return $"Profil adı en çok {EnUzunAd} karakter olabilir.";
        if (Bul(ad) is { } p && !(mevcutAd is not null && AdKarsilastirici.Equals(p.Ad, mevcutAd)))
            return "Bu adda bir profil zaten var.";
        return null;
    }

    public Profil Ekle(string ad, AydinlatmaAyarlari ayarlar)
    {
        AdiDogrula(ad, null);
        var p = new Profil(ad.Trim(), ayarlar);
        Kaydet([.. _profiller, p]);
        return p;
    }

    public void Guncelle(string ad, AydinlatmaAyarlari ayarlar) =>
        Kaydet(_profiller.Select(p => AdKarsilastirici.Equals(p.Ad, ad) ? p with { Ayarlar = ayarlar } : p).ToList());

    public void YenidenAdlandir(string eskiAd, string yeniAd)
    {
        AdiDogrula(yeniAd, eskiAd);
        Kaydet(_profiller.Select(p => AdKarsilastirici.Equals(p.Ad, eskiAd) ? p with { Ad = yeniAd.Trim() } : p).ToList());
    }

    public void Sil(string ad) => Kaydet(_profiller.Where(p => !AdKarsilastirici.Equals(p.Ad, ad)).ToList());

    private void AdiDogrula(string ad, string? mevcut)
    {
        if (AdHatasi(ad, mevcut) is { } hata) throw new ArgumentException(hata, nameof(ad));
    }

    // Bellekteki liste, yalnızca dosyaya yazma başarılı olursa değişir.
    private void Kaydet(List<Profil> yeni)
    {
        JsonDosyasi.Yaz(_yol, yeni);
        _profiller = yeni;
    }

    private static List<Profil> HazirProfiller()
    {
        var v = new AydinlatmaAyarlari();
        return
        [
            new("Oyun profili", v with { Efekt = EfektTuru.SabitIsik, Renk = Renk.Bayttan(120, 0, 0), DalgaTuru = DalgaTuru.Ates, DalgaHizi = 65, SonmeSuresi = 0.25 }),
            new("Gece profili", v with { Efekt = EfektTuru.NefesAlanIsik, Renk = Renk.Bayttan(120, 40, 220), Parlaklik = 30, AnimasyonHizi = 25, DalgaTuru = DalgaTuru.ParlayipSonen, DalgaRengi = Renk.Bayttan(150, 50, 255), DalgaParlakligi = 45, SonmeSuresi = 0.8 }),
            new("Günlük kullanım", v with { Efekt = EfektTuru.SabitIsik, Renk = Renk.Bayttan(255, 255, 255), Parlaklik = 55, DalgaTuru = DalgaTuru.Mavi, YayilmaYogunlugu = 35 }),
            new("Neon profili", v with { Efekt = EfektTuru.NeonIsik, Parlaklik = 100, AnimasyonHizi = 50, DalgaTuru = DalgaTuru.MorNeon }),
            new("Dalga profili", v with { Efekt = EfektTuru.DenizDalgasi, AnimasyonHizi = 40, DalgaTuru = DalgaTuru.BuzMavisi, YayilmaYogunlugu = 80 }),
            new("Kişisel profil", v),
        ];
    }
}
