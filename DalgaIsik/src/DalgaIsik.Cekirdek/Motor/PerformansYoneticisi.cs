namespace DalgaIsik.Cekirdek.Motor;

/// <summary>
/// Kare hızını gereksinime göre belirler: kimse görmüyorsa ve donanıma da gönderilmiyorsa hiç hesaplama yapılmaz.
/// </summary>
public sealed class PerformansYoneticisi
{
    private volatile bool _onizlemeGorunur;
    private volatile bool _pencereEtkin;
    private volatile bool _donanimEtkin;
    private volatile int _onizlemeHizi = 60;

    public const int ArkaPlanHizi = 30;

    /// <summary>Ekran kartı hızlandırması yoksa (sanal makine, uzak masaüstü) önizleme işlemciyle çizilir; hız sınırlanır.</summary>
    public bool YazilimlaCizim { get; init; }

    public event Action? Degisti;

    public bool OnizlemeGorunur { get => _onizlemeGorunur; set { if (_onizlemeGorunur != value) { _onizlemeGorunur = value; Degisti?.Invoke(); } } }
    public bool PencereEtkin { get => _pencereEtkin; set { if (_pencereEtkin != value) { _pencereEtkin = value; Degisti?.Invoke(); } } }
    public bool DonanimEtkin { get => _donanimEtkin; set { if (_donanimEtkin != value) { _donanimEtkin = value; Degisti?.Invoke(); } } }
    public int OnizlemeHizi { get => _onizlemeHizi; set { _onizlemeHizi = Math.Clamp(value, 15, 60); Degisti?.Invoke(); } }

    /// <summary>Saniyedeki kare sayısı; 0 ise döngü tamamen uyur.</summary>
    public int HedefKareHizi =>
        _onizlemeGorunur && _pencereEtkin && !YazilimlaCizim ? _onizlemeHizi
        : _onizlemeGorunur || _donanimEtkin ? Math.Min(ArkaPlanHizi, _onizlemeHizi)
        : 0;
}
