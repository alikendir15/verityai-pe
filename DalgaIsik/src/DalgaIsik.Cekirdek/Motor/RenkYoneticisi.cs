using DalgaIsik.Cekirdek.Modeller;

namespace DalgaIsik.Cekirdek.Motor;

/// <summary>Hazır renkler, renk uzayı dönüşümleri ve palet geçişleri.</summary>
public static class RenkYoneticisi
{
    public static IReadOnlyList<(string Ad, Renk Renk)> HazirRenkler { get; } =
    [
        ("Kırmızı", Renk.Bayttan(255, 30, 30)), ("Mavi", Renk.Bayttan(30, 90, 255)),
        ("Yeşil", Renk.Bayttan(30, 220, 80)), ("Mor", Renk.Bayttan(150, 50, 255)),
        ("Turuncu", Renk.Bayttan(255, 130, 0)), ("Sarı", Renk.Bayttan(255, 220, 20)),
        ("Pembe", Renk.Bayttan(255, 70, 170)), ("Turkuaz", Renk.Bayttan(20, 220, 220)),
        ("Beyaz", Renk.Bayttan(255, 255, 255)),
    ];

    /// <param name="ton">0–1; aralık dışındaki değerler sarılır.</param>
    public static Renk TondanRenge(float ton, float doygunluk = 1, float deger = 1)
    {
        float h = (ton - MathF.Floor(ton)) * 6f;
        float Bilesen(float n)
        {
            float k = (n + h) % 6f;
            return deger - deger * doygunluk * Math.Clamp(MathF.Min(k, 4f - k), 0f, 1f);
        }
        return new Renk(Bilesen(5), Bilesen(3), Bilesen(1));
    }

    public static (float Ton, float Doygunluk, float Deger) RenktenTona(Renk c)
    {
        float max = c.EnBuyuk, min = MathF.Min(c.R, MathF.Min(c.G, c.B)), fark = max - min;
        if (fark <= 0.0001f) return (0, 0, max);
        float h = max == c.R ? (c.G - c.B) / fark : max == c.G ? 2 + (c.B - c.R) / fark : 4 + (c.R - c.G) / fark;
        h /= 6f;
        return (h < 0 ? h + 1 : h, fark / max, max);
    }

    /// <summary>Uçları birleşik (döngüsel) palette yumuşak geçiş.</summary>
    public static Renk DonguselPalet(ReadOnlySpan<Renk> palet, float t)
    {
        t = (t - MathF.Floor(t)) * palet.Length;
        int i = Math.Min((int)t, palet.Length - 1);
        return Renk.Karistir(palet[i], palet[(i + 1) % palet.Length], Yumusat(t - i));
    }

    /// <summary>0–1 arasında, uçları birleşmeyen palet.</summary>
    public static Renk DogrusalPalet(ReadOnlySpan<Renk> palet, float t)
    {
        t = Math.Clamp(t, 0f, 1f) * (palet.Length - 1);
        int i = Math.Min((int)t, palet.Length - 2);
        return Renk.Karistir(palet[i], palet[i + 1], t - i);
    }

    public static float Yumusat(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}
