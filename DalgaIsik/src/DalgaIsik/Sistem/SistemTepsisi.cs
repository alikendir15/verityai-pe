using Forms = System.Windows.Forms;

namespace DalgaIsik.Sistem;

/// <summary>Bildirim alanındaki simge ve menüsü.</summary>
internal sealed class SistemTepsisi : IDisposable
{
    private readonly Forms.NotifyIcon _simge;
    private readonly Forms.ToolStripMenuItem _calistir;
    private bool _bilgiVerildi;

    public SistemTepsisi(System.IO.Stream simge, Action goster, Action calistirDurdur, Action cik)
    {
        _calistir = new Forms.ToolStripMenuItem("Işığı başlat", null, (_, _) => calistirDurdur());
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Dalga Işık'ı aç", null, (_, _) => goster());
        menu.Items.Add(_calistir);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Çıkış", null, (_, _) => cik());
        _simge = new Forms.NotifyIcon
        { Icon = new System.Drawing.Icon(simge), Text = "Dalga Işık", ContextMenuStrip = menu, Visible = true };
        _simge.DoubleClick += (_, _) => goster();
    }

    public void DurumuGoster(bool calisiyor)
    {
        _calistir.Text = calisiyor ? "Işığı durdur" : "Işığı başlat";
        _simge.Text = calisiyor ? "Dalga Işık – çalışıyor" : "Dalga Işık – durduruldu";
    }

    public void ArkaPlanBilgisi()
    {
        if (_bilgiVerildi) return;
        _bilgiVerildi = true;
        _simge.ShowBalloonTip(3000, "Dalga Işık", "Arka planda çalışmayı sürdürüyor. Açmak için simgeye çift tıklayın.", Forms.ToolTipIcon.None);
    }

    public void Dispose()
    {
        _simge.Visible = false;
        _simge.Dispose();
    }
}
