using System.Windows;
using System.Windows.Controls.Primitives;

namespace DalgaIsik.Arayuz;

/// <summary>Sütun sayısını, öğeler verilen genişliğin altına düşmeyecek biçimde ayarlayan ızgara.</summary>
public sealed class UyarlanirIzgara : UniformGrid
{
    public double EnAzEn { get; set; } = 120;
    public int EnCokSutun { get; set; } = 3;

    protected override Size MeasureOverride(Size s)
    {
        int sutun = double.IsInfinity(s.Width) ? EnCokSutun : Math.Clamp((int)(s.Width / EnAzEn), 1, EnCokSutun);
        if (Columns != sutun) Columns = sutun;
        return base.MeasureOverride(s);
    }
}
