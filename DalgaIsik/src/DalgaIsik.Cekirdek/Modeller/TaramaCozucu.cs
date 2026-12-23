namespace DalgaIsik.Cekirdek.Modeller;

/// <summary>Windows Ham Girdi (Raw Input) klavye iletisini fiziksel tuşa çevirir.</summary>
public static class TaramaCozucu
{
    private const int Birakildi = 1, E0 = 2, E1 = 4;

    /// <returns>Tuş sırası; düzende karşılığı olmayan veya sahte iletiler için -1.</returns>
    public static int Coz(ushort tarama, ushort bayrak, ushort sanalTus, out bool basildi)
    {
        basildi = (bayrak & Birakildi) == 0;
        if ((bayrak & E1) != 0) return tarama == 0x1D ? KlavyeDuzeni.TaramadanBul(KlavyeDuzeni.DuraklatTaramasi) : -1;
        if (sanalTus == 0xFF) return -1; // Pause ve PrtSc dizilerinin sahte parçaları
        int kod = tarama & 0x7F;
        if ((bayrak & E0) != 0)
        {
            if (kod is 0x2A or 0x36) return -1; // sahte Shift
            if (kod == 0x46) return KlavyeDuzeni.TaramadanBul(KlavyeDuzeni.DuraklatTaramasi); // Ctrl+Pause
            kod |= 0xE000;
        }
        else if (kod == 0x54) kod = 0xE037; // Alt+PrtSc
        return KlavyeDuzeni.TaramadanBul(kod);
    }
}
