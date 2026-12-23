using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DalgaIsik.Cekirdek.Depolama;

/// <summary>JSON dosyalarını yarım kalmaya karşı güvenli biçimde okur ve yazar.</summary>
internal static class JsonDosyasi
{
    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Türkçe harfler okunur kalsın
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Dosya yoksa boş döner. Bozuksa ".bozuk" adıyla saklar ve <paramref name="bozuk"/> doğru olur.</summary>
    public static T? Oku<T>(string yol, out bool bozuk) where T : class
    {
        bozuk = false;
        if (!File.Exists(yol)) return null;
        try
        {
            T? sonuc = JsonSerializer.Deserialize<T>(File.ReadAllText(yol), Secenekler);
            if (sonuc is not null) return sonuc;
        }
        catch (JsonException) { }
        bozuk = true;
        File.Copy(yol, yol + ".bozuk", overwrite: true);
        return null;
    }

    public static void Yaz<T>(string yol, T deger)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(yol)!);
        string gecici = yol + ".gecici";
        File.WriteAllText(gecici, JsonSerializer.Serialize(deger, Secenekler));
        File.Move(gecici, yol, overwrite: true);
    }
}
