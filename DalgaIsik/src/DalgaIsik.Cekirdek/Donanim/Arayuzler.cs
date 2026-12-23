using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Donanim;

/// <summary>Kullanıcıya gösterilebilir Türkçe ileti taşıyan donanım hatası.</summary>
public sealed class DonanimHatasi(string ileti, Exception? ic = null) : Exception(ileti, ic);

/// <summary>Belgelenmiş bir arayüz üzerinden denetlenebilen klavye.</summary>
public interface IAydinlatmaCihazi : IDisposable
{
    string Ad { get; }
    string Yontem { get; }
    AydinlatmaYetenegi Yetenek { get; }
    bool CokRenkli { get; }
    int LambaSayisi { get; }

    /// <summary>Başka bir uygulama öndeyken de denetim sürüyor mu?</summary>
    bool ArkaPlandaCalisir { get; }

    /// <summary>Kullanıcının bilmesi gereken sınırlama; yoksa boş.</summary>
    string Not { get; }
    TimeSpan EnAzAralik { get; }

    /// <summary>Denetimi alır. Bu çağrıya kadar cihaza hiçbir şey yazılmaz.</summary>
    void Baslat();

    /// <summary>105 tuşluk kareyi cihaza yollar.</summary>
    /// <returns>Kare uygulandıysa doğru; denetim geçici olarak başka uygulamadaysa yanlış.</returns>
    bool Gonder(ReadOnlySpan<Renk> kare);

    /// <summary>Denetimi bırakır ve mümkünse önceki aydınlatmayı geri getirir. Yeniden başlatılabilir.</summary>
    void Birak();
}

public sealed record BulmaSonucu(string Yontem, bool Erisilebilir, string Aciklama, IReadOnlyList<IAydinlatmaCihazi> Cihazlar);

public interface ICihazBulucu
{
    string Yontem { get; }
    Task<BulmaSonucu> BulAsync(CancellationToken iptal);
}

public sealed record DonanimRaporu(string Bilgisayar, IReadOnlyList<string> Klavyeler,
    IReadOnlyList<BulmaSonucu> Yontemler, IReadOnlyList<string> Oneriler)
{
    public IEnumerable<IAydinlatmaCihazi> Cihazlar => Yontemler.SelectMany(y => y.Cihazlar);
}
