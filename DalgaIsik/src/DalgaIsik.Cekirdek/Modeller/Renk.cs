using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DalgaIsik.Cekirdek.Modeller;

/// <summary>Bileşenleri 0–1 aralığında tutulan renk.</summary>
[JsonConverter(typeof(RenkJsonDonusturucu))]
public readonly record struct Renk(float R, float G, float B)
{
    public static readonly Renk Siyah = new(0, 0, 0);

    public float EnBuyuk => MathF.Max(R, MathF.Max(G, B));

    public byte KirmiziBayt => Bayt(R);
    public byte YesilBayt => Bayt(G);
    public byte MaviBayt => Bayt(B);

    public static Renk operator *(Renk c, float k) => new(c.R * k, c.G * k, c.B * k);
    public static Renk operator +(Renk a, Renk b) => new(a.R + b.R, a.G + b.G, a.B + b.B);

    public static Renk Karistir(Renk a, Renk b, float t) =>
        new(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);

    public static Renk Bayttan(byte r, byte g, byte b) => new(r / 255f, g / 255f, b / 255f);

    /// <summary>Taşan bileşenleri ton bozulmadan sınırlar.</summary>
    public Renk Sinirla()
    {
        float m = EnBuyuk;
        return m > 1f ? this * (1f / m) : this;
    }

    public string Onaltilik => $"#{KirmiziBayt:X2}{YesilBayt:X2}{MaviBayt:X2}";

    public static bool OnaltiliktanCoz(string? metin, out Renk renk)
    {
        renk = Siyah;
        string s = (metin ?? "").Trim().TrimStart('#');
        if (s.Length != 6 || !uint.TryParse(s, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint d))
            return false;
        renk = Bayttan((byte)(d >> 16), (byte)(d >> 8), (byte)d);
        return true;
    }

    private static byte Bayt(float v) => (byte)Math.Clamp((int)(v * 255f + 0.5f), 0, 255);
}

/// <summary>Renkleri dosyada "#RRGGBB" biçiminde saklar.</summary>
public sealed class RenkJsonDonusturucu : JsonConverter<Renk>
{
    public override Renk Read(ref Utf8JsonReader reader, Type tur, JsonSerializerOptions secenek) =>
        reader.TokenType == JsonTokenType.String && Renk.OnaltiliktanCoz(reader.GetString(), out Renk r)
            ? r
            : throw new JsonException("Geçersiz renk değeri.");

    public override void Write(Utf8JsonWriter writer, Renk deger, JsonSerializerOptions secenek) =>
        writer.WriteStringValue(deger.Onaltilik);
}
