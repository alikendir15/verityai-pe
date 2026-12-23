namespace DalgaIsik.Cekirdek.Modeller;

/// <summary>Klavye donanımının ışıkları ne kadar ayrıntılı denetlenebildiğini belirtir.</summary>
public enum AydinlatmaYetenegi { Yok, TekBolge, CokBolge, TusBazli }

public sealed record EfektTanimi(EfektTuru Tur, string Ad, string Aciklama, AydinlatmaYetenegi Gereken, bool RenkSecilebilir)
{
    /// <summary>Tek renkli klavyede de anlamlı mı (yalnızca parlaklık değişimi yeterli mi)?</summary>
    public bool TekRenkteCalisir => Tur is EfektTuru.DalgaliIsik or EfektTuru.TersDalga
        or EfektTuru.NefesAlanIsik or EfektTuru.SabitIsik;

    public bool Destekler(AydinlatmaYetenegi yetenek, bool cokRenkli) =>
        yetenek != AydinlatmaYetenegi.Yok && yetenek >= Gereken && (cokRenkli || TekRenkteCalisir);
}

public sealed record DalgaTanimi(DalgaTuru Tur, string Ad, bool RenkSecilebilir);

public static class Tanimlar
{
    public static IReadOnlyList<EfektTanimi> Efektler { get; } =
    [
        new(EfektTuru.DalgaliIsik, "Dalgalı ışık", "Seçilen yönde akan yumuşak dalga", AydinlatmaYetenegi.CokBolge, true),
        new(EfektTuru.TersDalga, "Ters dalga", "Seçilen yönün tersine akan dalga", AydinlatmaYetenegi.CokBolge, true),
        new(EfektTuru.NefesAlanIsik, "Nefes alan ışık", "Yavaşça parlayıp söner", AydinlatmaYetenegi.TekBolge, true),
        new(EfektTuru.RenkGecisliDalga, "Renk geçişli dalga", "Birbirini izleyen renkler", AydinlatmaYetenegi.CokBolge, true),
        new(EfektTuru.DenizDalgasi, "Deniz dalgası", "Mavi, turkuaz ve lacivert", AydinlatmaYetenegi.CokBolge, false),
        new(EfektTuru.Ates, "Ateş efekti", "Kırmızı, turuncu, sarı alevler", AydinlatmaYetenegi.CokBolge, false),
        new(EfektTuru.KuzeyIsiklari, "Kuzey ışıkları", "Yeşil, mavi, mor perdeler", AydinlatmaYetenegi.CokBolge, false),
        new(EfektTuru.NeonIsik, "Neon ışık", "Hareketli parlak neon şeritler", AydinlatmaYetenegi.CokBolge, false),
        new(EfektTuru.Gokkusagi, "Gökkuşağı", "Bütün renkler sürekli akar", AydinlatmaYetenegi.CokBolge, false),
        new(EfektTuru.SabitIsik, "Sabit ışık", "Seçilen renk sürekli yanar", AydinlatmaYetenegi.TekBolge, true),
        new(EfektTuru.RastgeleIsik, "Rastgele ışık", "Tuşlar ayrı ayrı renk değiştirir", AydinlatmaYetenegi.TusBazli, false),
    ];

    public static IReadOnlyList<DalgaTanimi> Dalgalar { get; } =
    [
        new(DalgaTuru.TekTus, "Tek tuştan", true),
        new(DalgaTuru.Gokkusagi, "Gökkuşağı", false),
        new(DalgaTuru.Mavi, "Mavi", false),
        new(DalgaTuru.Kirmizi, "Kırmızı", false),
        new(DalgaTuru.MorNeon, "Mor neon", false),
        new(DalgaTuru.Ates, "Ateş", false),
        new(DalgaTuru.BuzMavisi, "Buz mavisi", false),
        new(DalgaTuru.ParlayipSonen, "Parlayıp sönen", true),
    ];

    public static IReadOnlyList<(EfektYonu Yon, string Ad)> Yonler { get; } =
    [
        (EfektYonu.SoldanSaga, "Soldan sağa"), (EfektYonu.SagdanSola, "Sağdan sola"),
        (EfektYonu.YukaridanAsagi, "Yukarıdan aşağı"), (EfektYonu.AsagidanYukari, "Aşağıdan yukarı"),
        (EfektYonu.MerkezdenDisa, "Merkezden dışa"),
    ];

    public static EfektTanimi Bul(EfektTuru tur) => Efektler.First(e => e.Tur == tur);

    public static string YetenekAdi(AydinlatmaYetenegi y) => y switch
    {
        AydinlatmaYetenegi.TekBolge => "Tek bölge",
        AydinlatmaYetenegi.CokBolge => "Çok bölge",
        AydinlatmaYetenegi.TusBazli => "Tuş bazlı",
        _ => "Denetlenemiyor",
    };
}
