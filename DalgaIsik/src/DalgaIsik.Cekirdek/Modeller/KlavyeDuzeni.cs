namespace DalgaIsik.Cekirdek.Modeller;

/// <summary>
/// Klavyedeki tek bir tuş. Konumlar standart tuş genişliği (1 birim) cinsindendir.
/// <paramref name="Tarama"/> fiziksel tarama kodudur; genişletilmiş (E0) tuşlarda 0xE000 eklenir.
/// <paramref name="KonumAdi"/> OpenRGB'nin fiziksel konum adıdır.
/// <paramref name="ChromaSatir"/>/<paramref name="ChromaSutun"/> Razer Chroma 6×22 ızgarasıdır.
/// </summary>
public sealed record Tus(int Sira, string Etiket, string Ust, string Ucuncu,
    float X, float Y, float En, float Boy, int Tarama, string KonumAdi, int ChromaSatir, int ChromaSutun)
{
    public float MerkezX => X + En / 2;
    public float MerkezY => Y + Boy / 2;
}

/// <summary>Tam boy (105 tuşlu, ISO) Türkçe Q klavye düzeni.</summary>
public static class KlavyeDuzeni
{
    public const float Genislik = 22.5f;
    public const float Yukseklik = 6.25f;
    public const int DuraklatTaramasi = 0xE11D;

    public static IReadOnlyList<Tus> Tuslar { get; } = Olustur();
    public static int TusSayisi => Tuslar.Count;

    private static readonly Dictionary<int, int> TaramaSozlugu = Tuslar.ToDictionary(t => t.Tarama, t => t.Sira);
    private static readonly Dictionary<string, int> AdSozlugu =
        Tuslar.ToDictionary(t => t.KonumAdi, t => t.Sira, StringComparer.OrdinalIgnoreCase);

    /// <summary>Tarama koduna karşılık gelen tuş sırası; yoksa -1.</summary>
    public static int TaramadanBul(int tarama) => TaramaSozlugu.GetValueOrDefault(tarama, -1);

    /// <summary>OpenRGB konum adından tuş sırası; "(ISO)" / "(ANSI)" ekleri ve ANSI ters bölü tuşu hesaba katılır.</summary>
    public static int AddanBul(string konumAdi)
    {
        if (AdSozlugu.TryGetValue(konumAdi, out int sira)) return sira;
        int ek = konumAdi.LastIndexOf(" (", StringComparison.Ordinal);
        string yalin = ek > 0 ? konumAdi[..ek] : konumAdi;
        return AdSozlugu.GetValueOrDefault(yalin == "\\" ? "#" : yalin, -1);
    }

    public static int EnYakin(float x, float y)
    {
        int enIyi = 0;
        float enAz = float.MaxValue;
        foreach (Tus t in Tuslar)
        {
            float dx = t.MerkezX - x, dy = t.MerkezY - y, d = dx * dx + dy * dy;
            if (d < enAz) (enAz, enIyi) = (d, t.Sira);
        }
        return enIyi;
    }

    private static List<Tus> Olustur()
    {
        var l = new List<Tus>(105);
        void T(string etiket, float x, float y, int tarama, string ad, int satir, int sutun,
            float en = 1, float boy = 1, string ust = "", string ucuncu = "") =>
            l.Add(new Tus(l.Count, etiket, ust, ucuncu, x, y, en, boy, tarama, ad, satir, sutun));

        // İşlev satırı
        T("Esc", 0, 0, 0x01, "Escape", 0, 1);
        for (int i = 0; i < 12; i++)
            T($"F{i + 1}", 2 + i + i / 4 * 0.5f, 0, i < 10 ? 0x3B + i : 0x57 + i - 10, $"F{i + 1}", 0, 3 + i);
        T("PrtSc", 15.25f, 0, 0xE037, "Print Screen", 0, 15);
        T("ScrLk", 16.25f, 0, 0x46, "Scroll Lock", 0, 16);
        T("Pause", 17.25f, 0, DuraklatTaramasi, "Pause/Break", 0, 17);

        // Rakam satırı
        const float y1 = 1.25f, y2 = 2.25f, y3 = 3.25f, y4 = 4.25f, y5 = 5.25f;
        T("\"", 0, y1, 0x29, "`", 1, 1, ust: "é");
        string[] ustler = ["!", "'", "^", "+", "%", "&", "/", "(", ")", "=", "?", "_"];
        string[] ucunculer = [">", "£", "#", "$", "½", "", "{", "[", "]", "}", "\\", "|"];
        string[] rakamlar = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "*", "-"];
        string[] rakamAdlari = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "="];
        for (int i = 0; i < 12; i++)
            T(rakamlar[i], 1 + i, y1, 0x02 + i, rakamAdlari[i], 1, 2 + i, ust: ustler[i], ucuncu: ucunculer[i]);
        T("← Sil", 13, y1, 0x0E, "Backspace", 1, 14, en: 2);
        T("Ins", 15.25f, y1, 0xE052, "Insert", 1, 15);
        T("Home", 16.25f, y1, 0xE047, "Home", 1, 16);
        T("PgUp", 17.25f, y1, 0xE049, "Page Up", 1, 17);
        T("Num", 18.5f, y1, 0x45, "Num Lock", 1, 18);
        T("/", 19.5f, y1, 0xE035, "Number Pad /", 1, 19);
        T("*", 20.5f, y1, 0x37, "Number Pad *", 1, 20);
        T("-", 21.5f, y1, 0x4A, "Number Pad -", 1, 21);

        // Q satırı
        T("Tab", 0, y2, 0x0F, "Tab", 2, 1, en: 1.5f);
        string[] q = ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "Ğ", "Ü"];
        string[] qAd = ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]"];
        for (int i = 0; i < 12; i++)
            T(q[i], 1.5f + i, y2, 0x10 + i, qAd[i], 2, 2 + i,
                ucuncu: i switch { 0 => "@", 2 => "€", 8 => "", 10 => "¨", 11 => "~", _ => "" });
        T("Enter", 13.5f, y2, 0x1C, "Enter", 3, 14, en: 1.5f, boy: 2);
        T("Del", 15.25f, y2, 0xE053, "Delete", 2, 15);
        T("End", 16.25f, y2, 0xE04F, "End", 2, 16);
        T("PgDn", 17.25f, y2, 0xE051, "Page Down", 2, 17);
        T("7", 18.5f, y2, 0x47, "Number Pad 7", 2, 18);
        T("8", 19.5f, y2, 0x48, "Number Pad 8", 2, 19);
        T("9", 20.5f, y2, 0x49, "Number Pad 9", 2, 20);
        T("+", 21.5f, y2, 0x4E, "Number Pad +", 2, 21, boy: 2);

        // A satırı
        T("Caps", 0, y3, 0x3A, "Caps Lock", 3, 1, en: 1.75f);
        string[] a = ["A", "S", "D", "F", "G", "H", "J", "K", "L", "Ş", "İ"];
        string[] aAd = ["A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'"];
        for (int i = 0; i < 11; i++)
            T(a[i], 1.75f + i, y3, 0x1E + i, aAd[i], 3, 2 + i, ucuncu: i switch { 0 => "æ", 1 => "ß", 9 => "´", _ => "" });
        T(",", 12.75f, y3, 0x2B, "#", 3, 13, ust: ";", ucuncu: "`");
        T("4", 18.5f, y3, 0x4B, "Number Pad 4", 3, 18);
        T("5", 19.5f, y3, 0x4C, "Number Pad 5", 3, 19);
        T("6", 20.5f, y3, 0x4D, "Number Pad 6", 3, 20);

        // Z satırı
        T("Shift", 0, y4, 0x2A, "Left Shift", 4, 1, en: 1.25f);
        T("<", 1.25f, y4, 0x56, "\\ (ISO)", 4, 2, ust: ">", ucuncu: "|");
        string[] z = ["Z", "X", "C", "V", "B", "N", "M", "Ö", "Ç", "."];
        string[] zAd = ["Z", "X", "C", "V", "B", "N", "M", ",", ".", "/"];
        for (int i = 0; i < 10; i++)
            T(z[i], 2.25f + i, y4, 0x2C + i, zAd[i], 4, 3 + i, ust: i == 9 ? ":" : "");
        T("Shift", 12.25f, y4, 0x36, "Right Shift", 4, 14, en: 2.75f);
        T("↑", 16.25f, y4, 0xE048, "Up Arrow", 4, 16);
        T("1", 18.5f, y4, 0x4F, "Number Pad 1", 4, 18);
        T("2", 19.5f, y4, 0x50, "Number Pad 2", 4, 19);
        T("3", 20.5f, y4, 0x51, "Number Pad 3", 4, 20);
        T("Enter", 21.5f, y4, 0xE01C, "Number Pad Enter", 4, 21, boy: 2);

        // Boşluk satırı
        T("Ctrl", 0, y5, 0x1D, "Left Control", 5, 1, en: 1.25f);
        T("Win", 1.25f, y5, 0xE05B, "Left Windows", 5, 2, en: 1.25f);
        T("Alt", 2.5f, y5, 0x38, "Left Alt", 5, 3, en: 1.25f);
        T("", 3.75f, y5, 0x39, "Space", 5, 7, en: 6.25f);
        T("AltGr", 10, y5, 0xE038, "Right Alt", 5, 11, en: 1.25f);
        T("Win", 11.25f, y5, 0xE05C, "Right Windows", 5, 12, en: 1.25f);
        T("Menü", 12.5f, y5, 0xE05D, "Menu", 5, 13, en: 1.25f);
        T("Ctrl", 13.75f, y5, 0xE01D, "Right Control", 5, 14, en: 1.25f);
        T("←", 15.25f, y5, 0xE04B, "Left Arrow", 5, 15);
        T("↓", 16.25f, y5, 0xE050, "Down Arrow", 5, 16);
        T("→", 17.25f, y5, 0xE04D, "Right Arrow", 5, 17);
        T("0", 18.5f, y5, 0x52, "Number Pad 0", 5, 19, en: 2);
        T(",", 20.5f, y5, 0x53, "Number Pad .", 5, 20);
        return l;
    }
}
