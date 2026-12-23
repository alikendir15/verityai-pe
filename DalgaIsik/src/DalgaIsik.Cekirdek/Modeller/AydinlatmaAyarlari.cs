namespace DalgaIsik.Cekirdek.Modeller;

public enum EfektTuru
{
    DalgaliIsik, TersDalga, NefesAlanIsik, RenkGecisliDalga, DenizDalgasi, Ates,
    KuzeyIsiklari, NeonIsik, Gokkusagi, SabitIsik, RastgeleIsik,
}

public enum EfektYonu { SoldanSaga, SagdanSola, YukaridanAsagi, AsagidanYukari, MerkezdenDisa }

public enum DalgaTuru { TekTus, Gokkusagi, Mavi, Kirmizi, MorNeon, Ates, BuzMavisi, ParlayipSonen }

/// <summary>
/// Bir profilin sakladığı bütün ışık ayarları. Değişmezdir; arayüz yeni kopya üretir,
/// animasyon iş parçacığı kilitsiz okur. Yüzde alanları 0–100 aralığındadır.
/// </summary>
public sealed record AydinlatmaAyarlari
{
    public EfektTuru Efekt { get; init; } = EfektTuru.DalgaliIsik;
    public EfektYonu Yon { get; init; } = EfektYonu.SoldanSaga;
    public Renk Renk { get; init; } = Renk.Bayttan(255, 59, 48);
    public Renk IkinciRenk { get; init; } = Renk.Bayttan(168, 60, 255);
    public double Parlaklik { get; init; } = 85;
    public double AnimasyonHizi { get; init; } = 45;
    public double EfektGenisligi { get; init; } = 50;
    public double RenkGecisSuresi { get; init; } = 0.6; // saniye

    public bool TusTepkisi { get; init; } = true;
    public DalgaTuru DalgaTuru { get; init; } = DalgaTuru.TekTus;
    public Renk DalgaRengi { get; init; } = Renk.Bayttan(255, 149, 0);
    public double DalgaHizi { get; init; } = 45;
    public double DalgaGenisligi { get; init; } = 35;
    public double DalgaParlakligi { get; init; } = 100;
    public double SonmeSuresi { get; init; } = 0.35; // saniye
    public double YayilmaYogunlugu { get; init; } = 60;
    public int EnCokDalga { get; init; } = 12;

    public const int DalgaSiniri = 32;

    /// <summary>Elle değiştirilmiş veya bozuk dosyalardan gelen değerleri geçerli aralığa çeker.</summary>
    public AydinlatmaAyarlari Dogrula() => this with
    {
        Efekt = Enum.IsDefined(Efekt) ? Efekt : EfektTuru.DalgaliIsik,
        Yon = Enum.IsDefined(Yon) ? Yon : EfektYonu.SoldanSaga,
        DalgaTuru = Enum.IsDefined(DalgaTuru) ? DalgaTuru : DalgaTuru.TekTus,
        Parlaklik = Math.Clamp(Parlaklik, 0, 100),
        AnimasyonHizi = Math.Clamp(AnimasyonHizi, 1, 100),
        EfektGenisligi = Math.Clamp(EfektGenisligi, 1, 100),
        RenkGecisSuresi = Math.Clamp(RenkGecisSuresi, 0, 3),
        DalgaHizi = Math.Clamp(DalgaHizi, 1, 100),
        DalgaGenisligi = Math.Clamp(DalgaGenisligi, 1, 100),
        DalgaParlakligi = Math.Clamp(DalgaParlakligi, 0, 100),
        SonmeSuresi = Math.Clamp(SonmeSuresi, 0.05, 3),
        YayilmaYogunlugu = Math.Clamp(YayilmaYogunlugu, 1, 100),
        EnCokDalga = Math.Clamp(EnCokDalga, 1, DalgaSiniri),
    };
}
