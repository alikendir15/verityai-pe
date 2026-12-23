using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Donanim;

/// <summary>Cihazın bildirdiği bir lamba. <paramref name="TusSirasi"/> bilinmiyorsa -1'dir.</summary>
public readonly record struct Lamba(float X, float Y, int TusSirasi);

/// <summary>
/// Cihaz lambalarını önizlemedeki tuşlarla eşler. Tuşu bilinen lambalar doğrudan eşlenir;
/// bilinmeyenler, bilinenlerden çıkarılan ölçekle konumuna en yakın tuşa bağlanır. Böylece
/// kısa (TKL, %60) klavyeler tam boy düzene gerilmeden yerleşir.
/// </summary>
public static class LambaEsleyici
{
    public static int[] Esle(IReadOnlyList<Lamba> lambalar)
    {
        var sonuc = new int[lambalar.Count];
        if (lambalar.Count == 0) return sonuc;

        var bilinen = lambalar.Where(l => l.TusSirasi >= 0).ToList();
        Func<float, float> fx = Olcek(lambalar, bilinen, l => l.X, t => t.MerkezX, 0.5f, KlavyeDuzeni.Genislik - 0.5f);
        Func<float, float> fy = Olcek(lambalar, bilinen, l => l.Y, t => t.MerkezY, 0.5f, KlavyeDuzeni.Yukseklik - 0.5f);
        for (int i = 0; i < sonuc.Length; i++)
            sonuc[i] = lambalar[i].TusSirasi >= 0
                ? lambalar[i].TusSirasi
                : KlavyeDuzeni.EnYakin(fx(lambalar[i].X), fy(lambalar[i].Y));
        return sonuc;
    }

    /// <summary>Lamba sayısı ve tanınan tuşlara göre, abartmadan yetenek belirler.</summary>
    public static AydinlatmaYetenegi YetenekBelirle(int lambaSayisi, int taninanTus) =>
        lambaSayisi <= 0 ? AydinlatmaYetenegi.Yok
        : taninanTus >= 40 ? AydinlatmaYetenegi.TusBazli
        : lambaSayisi >= 3 ? AydinlatmaYetenegi.CokBolge
        : AydinlatmaYetenegi.TekBolge;

    private static Func<float, float> Olcek(IReadOnlyList<Lamba> tumu, List<Lamba> bilinen,
        Func<Lamba, float> kaynak, Func<Tus, float> hedef, float hedefAz, float hedefCok)
    {
        // En küçük kareler doğrusu: yeterli ve yayılmış örnek varsa.
        if (bilinen.Count >= 6)
        {
            float ox = bilinen.Average(kaynak), oy = bilinen.Average(l => hedef(KlavyeDuzeni.Tuslar[l.TusSirasi]));
            float pay = 0, payda = 0;
            foreach (Lamba l in bilinen)
            {
                float dx = kaynak(l) - ox;
                pay += dx * (hedef(KlavyeDuzeni.Tuslar[l.TusSirasi]) - oy);
                payda += dx * dx;
            }
            if (payda > 1e-9f)
            {
                float egim = pay / payda;
                return v => oy + (v - ox) * egim;
            }
        }
        float az = tumu.Min(kaynak), cok = tumu.Max(kaynak);
        if (cok - az < 1e-6f) return _ => (hedefAz + hedefCok) / 2;
        return v => hedefAz + (v - az) / (cok - az) * (hedefCok - hedefAz);
    }
}
