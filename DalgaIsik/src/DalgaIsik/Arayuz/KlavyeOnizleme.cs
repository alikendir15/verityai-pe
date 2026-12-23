using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DalgaIsik.Cekirdek.Modeller;
using Color = System.Windows.Media.Color;

namespace DalgaIsik.Arayuz;

/// <summary>
/// Türkçe Q klavye önizlemesi. Her tuş ayrı görsel öğedir (DrawingVisual); çizimler bir kez üretilir,
/// karelerde yalnızca fırça renkleri değişir. Böylece yerleşim ve yeniden çizim maliyeti oluşmaz.
/// </summary>
public sealed class KlavyeOnizleme : FrameworkElement
{
    private const double Birim = 40, Bosluk = 1.7, Kenar = 10;
    private const double TuvalEn = KlavyeDuzeni.Genislik * Birim + Kenar * 2, TuvalBoy = KlavyeDuzeni.Yukseklik * Birim + Kenar * 2;

    private sealed class TusGorseli
    {
        public required DrawingVisual Gorsel;
        public required SolidColorBrush Isik, Yazi;
        public readonly TranslateTransform Kayma = new();
        public int SonRenk = -1;
    }

    private static readonly Color YaziRengi = Color.FromRgb(0x82, 0x82, 0x8E);
    private readonly ContainerVisual _tuval = new();
    private readonly MatrixTransform _olcek = new();
    private readonly TusGorseli[] _tuslar;
    private readonly object _kilit = new();
    private readonly Renk[] _gelen = new Renk[KlavyeDuzeni.TusSayisi], _cizilen = new Renk[KlavyeDuzeni.TusSayisi];
    private bool _cizimBekliyor;

    /// <summary>Kullanıcı önizlemedeki bir tuşa fareyle tıkladı.</summary>
    public event Action<int>? TusTiklandi;

    public int CizilenKare { get; private set; }

    public KlavyeOnizleme()
    {
        _tuval.Transform = _olcek;
        AddVisualChild(_tuval);
        _tuval.Children.Add(Govde());
        // Işıma katmanı tuş kapaklarının altında kalsın diye önce eklenir.
        var isimalar = new ContainerVisual();
        var kapaklar = new ContainerVisual();
        _tuval.Children.Add(isimalar);
        _tuval.Children.Add(kapaklar);
        _tuslar = KlavyeDuzeni.Tuslar.Select(t => TusOlustur(t, isimalar, kapaklar)).ToArray();
        Cursor = Cursors.Hand;
    }

    /// <summary>Herhangi bir iş parçacığından çağrılabilir. Arayüz yetişemezse ara kareler atlanır.</summary>
    public void KareAl(ReadOnlySpan<Renk> kare)
    {
        lock (_kilit)
        {
            kare.CopyTo(_gelen);
            if (_cizimBekliyor) return;
            _cizimBekliyor = true;
        }
        Dispatcher.BeginInvoke(DispatcherPriority.Render, Guncelle);
    }

    public void TusDurumu(int sira, bool basili) => _tuslar[sira].Kayma.Y = basili ? 2 : 0;

    private void Guncelle()
    {
        lock (_kilit)
        {
            _gelen.CopyTo(_cizilen, 0);
            _cizimBekliyor = false;
        }
        CizilenKare++;
        for (int i = 0; i < _tuslar.Length; i++)
        {
            Renk c = _cizilen[i];
            TusGorseli t = _tuslar[i];
            // Gözle ayırt edilemeyen (256'da 2'den küçük) farklar için yeniden çizim yapılmaz.
            int kod = (c.KirmiziBayt & 0xFE) << 16 | (c.YesilBayt & 0xFE) << 8 | c.MaviBayt & 0xFE;
            if (kod == t.SonRenk) continue;
            t.SonRenk = kod;

            // Karanlık, siyah boya yerine saydamlıkla gösterilir; tuş kapağının dokusu kaybolmaz.
            float m = Math.Min(1f, c.EnBuyuk);
            Renk saf = m > 0.001f ? c * (1f / m) : Renk.Siyah;
            t.Isik.Color = Color.FromArgb((byte)(m * 255), saf.KirmiziBayt, saf.YesilBayt, saf.MaviBayt);
            Renk yazi = Renk.Karistir(Renk.Bayttan(YaziRengi.R, YaziRengi.G, YaziRengi.B),
                Renk.Karistir(saf, new Renk(1, 1, 1), 0.72f), MathF.Min(1f, m * 1.4f));
            t.Yazi.Color = yazi.Medya();
        }
    }

    private static DrawingVisual Govde()
    {
        var g = new DrawingVisual();
        using DrawingContext d = g.RenderOpen();
        var zemin = new LinearGradientBrush(Color.FromRgb(0x1D, 0x1D, 0x23), Color.FromRgb(0x10, 0x10, 0x14), 90);
        var cizgi = new Pen(new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x3D)), 1);
        zemin.Freeze();
        cizgi.Freeze();
        d.DrawRoundedRectangle(zemin, cizgi, new Rect(0.5, 0.5, TuvalEn - 1, TuvalBoy - 1), 12, 12);
        return g;
    }

    private static TusGorseli TusOlustur(Tus t, ContainerVisual isimalar, ContainerVisual kapaklar)
    {
        var isik = new SolidColorBrush(Colors.Transparent);
        var yazi = new SolidColorBrush(YaziRengi);
        var kutu = new Rect(Kenar + t.X * Birim + Bosluk, Kenar + t.Y * Birim + Bosluk, t.En * Birim - 2 * Bosluk, t.Boy * Birim - 2 * Bosluk);
        bool isoEnter = t.KonumAdi == "Enter";

        var isima = new DrawingVisual();
        using (DrawingContext d = isima.RenderOpen())
            foreach ((double yayilma, double saydamlik) in new[] { (6.0, 0.15), (2.4, 0.40) })
            {
                d.PushOpacity(saydamlik);
                d.DrawGeometry(isik, null, Bicim(kutu, yayilma, isoEnter));
                d.Pop();
            }
        isimalar.Children.Add(isima);

        var g = new DrawingVisual();
        var sonuc = new TusGorseli { Gorsel = g, Isik = isik, Yazi = yazi };
        g.Transform = sonuc.Kayma;
        using (DrawingContext d = g.RenderOpen())
        {
            d.DrawGeometry(Dondur(new SolidColorBrush(Color.FromRgb(0x0B, 0x0B, 0x0E))), null, Bicim(kutu, 0, isoEnter));
            d.PushOpacity(0.85);
            d.DrawGeometry(isik, null, Bicim(kutu, 0, isoEnter));
            d.Pop();
            Rect ust = kutu;
            ust.Inflate(-2.2, -2.6);
            ust.Offset(0, -0.9);
            Geometry yuz = Bicim(ust, 0, isoEnter);
            d.DrawGeometry(Dondur(new LinearGradientBrush(Color.FromRgb(0x2B, 0x2B, 0x33), Color.FromRgb(0x1E, 0x1E, 0x25), 90)), null, yuz);
            d.PushOpacity(0.52);
            d.DrawGeometry(isik, null, yuz);
            d.Pop();
            YaziCiz(d, t, ust, yazi);
        }
        kapaklar.Children.Add(g);
        return sonuc;
    }

    private static void YaziCiz(DrawingContext d, Tus t, Rect k, Brush firca)
    {
        FormattedText Metin(string s, double boy) => new(s, CultureInfo.GetCultureInfo("tr-TR"), FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI, Open Sans, Arial"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), boy, firca, 1.25);

        if (t.Ust.Length > 0)
        {
            d.DrawText(Metin(t.Ust, 9.5), new Point(k.X + 5, k.Y + 2));
            FormattedText alt = Metin(t.Etiket, 11);
            d.DrawText(alt, new Point(k.X + 5, k.Bottom - alt.Height - 1.5));
        }
        else
        {
            FormattedText m = Metin(t.Etiket, t.Etiket.Length == 1 ? 13 : 9.5);
            // Harfler sol üstte, uzun adlı tuşlar ortada.
            bool harf = t.Etiket.Length == 1 && char.IsLetter(t.Etiket[0]);
            d.DrawText(m, harf ? new Point(k.X + 6, k.Y + 3) : new Point(k.X + (k.Width - m.Width) / 2, k.Y + (Math.Min(k.Height, Birim) - m.Height) / 2 - 1));
        }
        if (t.Ucuncu.Length > 0)
        {
            FormattedText u = Metin(t.Ucuncu, 9);
            d.DrawText(u, new Point(k.Right - u.Width - 5, k.Bottom - u.Height - 2));
        }
    }

    private static Geometry Bicim(Rect r, double yayilma, bool isoEnter)
    {
        r.Inflate(yayilma, yayilma);
        double yaricap = 5 + yayilma;
        Geometry g = new RectangleGeometry(r, yaricap, yaricap);
        if (isoEnter)
        {
            // ISO Enter: alt yarısı soldan çeyrek tuş dar L biçimi.
            double ustBoy = r.Height - Birim;
            var ustParca = new RectangleGeometry(new Rect(r.X, r.Y, r.Width, ustBoy), yaricap, yaricap);
            var altParca = new RectangleGeometry(new Rect(r.X + Birim * 0.25, r.Y, r.Width - Birim * 0.25, r.Height), yaricap, yaricap);
            g = Geometry.Combine(ustParca, altParca, GeometryCombineMode.Union, null);
        }
        return Dondur(g);
    }

    private static T Dondur<T>(T nesne) where T : Freezable
    {
        nesne.Freeze();
        return nesne;
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _tuval;

    protected override Size MeasureOverride(Size s)
    {
        double k = Math.Min(s.Width / TuvalEn, s.Height / TuvalBoy);
        if (double.IsInfinity(k)) k = 1;
        return new Size(TuvalEn * k, TuvalBoy * k);
    }

    protected override Size ArrangeOverride(Size s)
    {
        double k = Math.Min(s.Width / TuvalEn, s.Height / TuvalBoy);
        _olcek.Matrix = new Matrix(k, 0, 0, k, (s.Width - TuvalEn * k) / 2, (s.Height - TuvalBoy * k) / 2);
        return s;
    }

    // Tuşların arasındaki boşluk da fareyi alsın.
    protected override HitTestResult HitTestCore(PointHitTestParameters p) => new PointHitTestResult(this, p.HitPoint);

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Matrix ters = _olcek.Matrix;
        if (!ters.HasInverse) return;
        ters.Invert();
        Point n = ters.Transform(e.GetPosition(this));
        double x = (n.X - Kenar) / Birim, y = (n.Y - Kenar) / Birim;
        Tus? t = KlavyeDuzeni.Tuslar.FirstOrDefault(t => x >= t.X && x < t.X + t.En && y >= t.Y && y < t.Y + t.Boy);
        if (t is not null) TusTiklandi?.Invoke(t.Sira);
    }
}

internal static class RenkUzantilari
{
    public static Color Medya(this Renk c) => Color.FromRgb(c.KirmiziBayt, c.YesilBayt, c.MaviBayt);
}
