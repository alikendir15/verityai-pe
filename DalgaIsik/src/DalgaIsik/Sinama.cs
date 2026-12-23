using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DalgaIsik.Arayuz;
using DalgaIsik.Cekirdek.Modeller;
using DalgaIsik.Sistem;

namespace DalgaIsik;

/// <summary>
/// "--sinama klasör [efekt|dalga|sayfa|acilis|olcum]" ile çalışan duman testi: sayfaları açar, görüntülerini ve kaynak
/// kullanımını kaydeder. Bölüm verilmezse tümü çalışır; bölümler ayrı süreçlerde eşzamanlı çalıştırılabilir.
/// Kullanıcının ayarlarına dokunmaz. Gerçek klavye testi değildir.
/// </summary>
internal static class Sinama
{
    public static async Task CalistirAsync(App uygulama, string klasor, string? bolum)
    {
        var gunluk = new StringBuilder();
        int kod = 1;
        bool Var(string b) => bolum is null || bolum == b;
        try
        {
            Directory.CreateDirectory(klasor);
            string veri = Path.Combine(klasor, "veri");
            if (Directory.Exists(veri)) Directory.Delete(veri, true);
            uygulama.DispatcherUnhandledException += (_, e) => gunluk.AppendLine("HATA: " + e.Exception);

            var model = new AnaModel(veri);
            var pencere = new AnaPencere(model);
            pencere.Baslat(tepside: false);
            await Task.Delay(2500);
            gunluk.AppendLine("Donanım: " + model.DonanimIletisi);
            foreach (string y in model.Rapor?.Yontemler.Select(y => $"  {y.Yontem}: {y.Aciklama}") ?? []) gunluk.AppendLine(y);

            foreach (EfektOgesi e in Var("efekt") ? model.Efektler : [])
            {
                model.SeciliEfekt = e;
                await Task.Delay(1100);
                Kaydet(pencere, Path.Combine(klasor, $"efekt-{(int)e.Tanim.Tur:00}.png"));
            }

            model.SeciliEfekt = model.Efektler.First(e => e.Tanim.Tur == EfektTuru.SabitIsik);
            model.AktifRenk = Renk.Bayttan(18, 10, 40);
            model.Sayfa = Sayfa.Dalga;
            await Task.Delay(900);
            foreach (DalgaTanimi d in Var("dalga") ? model.Dalgalar : [])
            {
                model.SeciliDalga = d;
                model.Dongu.TusaBasildi(KlavyeDuzeni.AddanBul("A"));
                model.Dongu.TusaBasildi(KlavyeDuzeni.AddanBul("Number Pad 5"));
                await Task.Delay(170);
                Kaydet(pencere, Path.Combine(klasor, $"dalga-{(int)d.Tur}.png"));
                await Task.Delay(900);
            }

            foreach (Sayfa s in Var("sayfa") ? new[] { Sayfa.Profiller, Sayfa.Donanim, Sayfa.Ayarlar, Sayfa.Hakkinda } : [])
            {
                model.Sayfa = s;
                await Task.Delay(600);
                Kaydet(pencere, Path.Combine(klasor, $"sayfa-{s}.png"));
            }

            if (Var("acilis"))
            {
                // Tepsiden gerçek açılış: animasyon başlamalı ve kendiliğinden kapanmalı.
                pencere.Acilis.Zorla = true;
                pencere.Hide();
                pencere.OneGetir();
                var sure = Stopwatch.StartNew();
                if (!pencere.Acilis.IsVisible) gunluk.AppendLine("HATA: Açılış animasyonu başlamadı.");
                while (pencere.Acilis.IsVisible && sure.ElapsedMilliseconds < 15000) await Task.Delay(20);
                gunluk.AppendLine(pencere.Acilis.IsVisible ? "HATA: Açılış animasyonu kapanmadı." : $"Açılış animasyonu: {sure.ElapsedMilliseconds} ms sürdü");

                foreach (int an in new[] { 250, 600, 900, 1350 })
                {
                    pencere.Acilis.Dondur(an);
                    await Task.Delay(150);
                    if (!pencere.Acilis.IsVisible) gunluk.AppendLine($"HATA: Açılış karesi {an} alınamadı.");
                    Kaydet(pencere, Path.Combine(klasor, $"acilis-{an:0000}.png"));
                }
            }

            if (Var("olcum"))
            {
                // Kaynak kullanımı: görünür animasyon ve gizli pencere
                model.Sayfa = Sayfa.Ana;
                model.SeciliEfekt = model.Efektler.First(e => e.Tanim.Tur == EfektTuru.KuzeyIsiklari);
                await Task.Delay(1000);
                await Olc("Görünür animasyon");
                pencere.Close(); // tepside çalışma açıkken yalnızca gizlenir
                await Task.Delay(500);
                for (int i = 1; i <= 3; i++) await Olc($"Tepside, klavyesiz ({i})");

                // Pencere gizliyken gerçek bir giriş olayı üretilir (tek başına etkisiz olan sol Shift).
                int solShift = KlavyeDuzeni.AddanBul("Left Shift");
                Yerel.TusYolla(0x2A, basili: true);
                await Task.Delay(60);
                Yerel.TusYolla(0x2A, basili: false);
                await Task.Delay(300);
                gunluk.AppendLine($"Arka planda tuş algılama: {(pencere.SonBasilanTus == solShift ? "çalışıyor" : "ALGILANMADI")}");
            }

            async Task Olc(string ad)
            {
                using var p = Process.GetCurrentProcess();
                TimeSpan once = p.TotalProcessorTime;
                int kare = pencere.CizilenKare;
                Dictionary<int, TimeSpan> isler = IsParcaciklari(p);
                var sure = Stopwatch.StartNew();
                await Task.Delay(4000);
                p.Refresh();
                double s = sure.Elapsed.TotalSeconds;
                gunluk.AppendLine($"{ad}: işlemci %{(p.TotalProcessorTime - once).TotalSeconds / s / Environment.ProcessorCount * 100:0.00}, "
                    + $"{(pencere.CizilenKare - kare) / s:0.0} kare/sn, bellek {p.PrivateMemorySize64 / 1048576} MB");
                // İşlemciyi en çok kullanan iş parçacıkları
                foreach ((int no, TimeSpan son) in IsParcaciklari(p).OrderByDescending(x => x.Value - isler.GetValueOrDefault(x.Key)).Take(4))
                    if ((son - isler.GetValueOrDefault(no)).TotalMilliseconds is > 40 and var ms)
                        gunluk.AppendLine($"    {Yerel.IsParcacigiAdi((uint)no)}: {ms:0} ms");
            }

            pencere.Kapat();
            kod = gunluk.ToString().Contains("HATA") ? 1 : 0;
        }
        catch (Exception h) { gunluk.AppendLine("HATA: " + h); }
        await File.WriteAllTextAsync(Path.Combine(klasor, "sonuc.txt"), gunluk.ToString());
        uygulama.Shutdown(kod);
    }

    private static Dictionary<int, TimeSpan> IsParcaciklari(Process p)
    {
        var sonuc = new Dictionary<int, TimeSpan>();
        foreach (ProcessThread t in p.Threads)
            try { sonuc[t.Id] = t.TotalProcessorTime; }
            catch (Exception h) when (h is InvalidOperationException or System.ComponentModel.Win32Exception) { } // o sırada kapandı
        return sonuc;
    }

    private static void Kaydet(Window p, string yol)
    {
        var kok = (FrameworkElement)p.Content;
        var b = new RenderTargetBitmap((int)kok.ActualWidth, (int)kok.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        b.Render(kok);
        var k = new PngBitmapEncoder { Frames = { BitmapFrame.Create(b) } };
        using FileStream f = File.Create(yol);
        k.Save(f);
    }
}
