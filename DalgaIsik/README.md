# Dalgora

Windows 10/11 için Türkçe klavye aydınlatma yazılımı. 11 hareketli efekt, basılan tuştan çevreye yayılan ışık dalgaları, canlı Türkçe Q klavye önizlemesi ve profil sistemi içerir.

Eski adı "Dalga Işık"tır; kaynak klasörleri ve ayar klasörü (`%APPDATA%\DalgaIsik`) uyumluluk için bu adı korur.

Geliştirici: Ali Kendir · C# / .NET 8 / WPF

Kurulumdan sonra **Ctrl + Alt + D** uygulamayı açar; tepsideyse penceresini öne getirir. Tuşu değiştirmek için Başlat menüsündeki Dalgora kısayolunun özelliklerini kullanın.

## Klavyem destekleniyor mu?

Dalgora yalnızca belgelenmiş arayüzleri kullanır. EC, BIOS veya rastgele bellek adreslerine yazmaz, sürücü yüklemez.

| Yöntem | Hangi klavyeler | Oyun sırasında (arka planda) |
|---|---|---|
| Windows Dinamik Aydınlatma (LampArray) | HID LampArray standardını destekleyenler | Yalnızca arka plan izni verilirse (aşağıda) |
| OpenRGB | [OpenRGB](https://openrgb.org)'nin desteklediği klavyeler; OpenRGB açık, SDK sunucusu çalışır olmalı | Evet |
| Razer Chroma | Razer klavyeler; Synapse ve Chroma kurulu olmalı | Evet |

Yalnızca Fn tuşuyla açılıp kapanan tek renk dizüstü ışıklarının çoğu bu yöntemlerle **denetlenemez**. Bu durumda bütün efektler yalnızca ekrandaki önizlemede çalışır ve uygulama bunu açıkça belirtir.

Klavyenin yeteneğine göre:

- **Tuş bazlı:** bütün efektler ve tuş dalgası klavyeye uygulanır.
- **Çok bölge:** rastgele ışık dışındaki efektler uygulanır; tuş dalgası yalnızca önizlemededir.
- **Tek bölge:** sabit ve nefes alan ışık uygulanır.
- **Tek renk:** yalnızca parlaklıkla anlatılabilen efektler (dalgalı, ters, nefes alan, sabit) uygulanır.

## Sınama durumu

**Gerçek bir ışıklı klavyeyle henüz sınanmadı.** OpenRGB ve Razer Chroma bağlantıları, bu protokolleri canlandıran sahte sunucularla sınandı. Windows Dinamik Aydınlatma kodu derlenir ancak uyumlu klavyeyle çalıştırılmadı. Arka plan izni paketi de denenmedi. Efekt motoru, profil sistemi ve donanım hata yönetimi otomatik testlidir. Uygulamanın açılışı, ekranları, arka planda tuş algılama, açılış animasyonu, kısayol tuşu ataması, kurulum ve kaldırma her gönderimde GitHub Actions üzerinde gerçek Windows'ta sınanır (klavye donanımı olmadan).

## Arka plan izni (Windows Dinamik Aydınlatma)

Windows, bir uygulama önde değilken klavye denetimini yalnızca paket kimliği olan uygulamalara verir. Kurulum klasöründeki `ArkaPlanIzni\IzinVer.ps1` bu kimliği kaydeder. Paket imzasız olduğundan Windows Geliştirici Modu gerekir; betik bunu kendisi açmaz. PowerShell'de:

```powershell
powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\Programs\Dalgora\ArkaPlanIzni\IzinVer.ps1"
```

Geri almak için sonuna `-Kaldir` ekleyin. OpenRGB ve Razer Chroma için bu adım gerekmez.

## Visual Studio 2022 ile açma

1. Visual Studio 2022 (17.11+) ve **.NET masaüstü geliştirme** iş yükü kurulu olmalıdır.
2. `DalgaIsik.sln` dosyasını açın, `DalgaIsik` projesini başlangıç projesi yapın, F5'e basın.

Komut satırından:

```powershell
dotnet build
dotnet test test/DalgaIsik.Testler
dotnet publish src/DalgaIsik -p:PublishProfile=TekDosya      # dagitim\uygulama\Dalgora.exe
makensis /INPUTCHARSET UTF8 kurulum\DalgaIsik.nsi            # dagitim\Dalgora-Kurulum-1.2.0.exe
```

`Dalgora.exe --sinama klasör` bütün ekranları açıp görüntülerini ve kaynak kullanımını klasöre yazan duman testidir.

## Yapı

| Sınıf | Görevi |
|---|---|
| `IsikMotoru`, `DalgaMotoru`, `RenkYoneticisi` | Efekt, tuş dalgası ve renk hesapları |
| `AnimasyonDongusu`, `PerformansYoneticisi` | Kare üretimi; kimse görmüyorsa ve klavyeye gitmiyorsa tamamen uyur |
| `DonanimTespit`, `KlavyeKontrol` | Klavyeyi yazmadan inceler; kareleri ayrı iş parçacığında klavyeye aktarır |
| `ProfilYoneticisi`, `AyarlarYoneticisi` | `%APPDATA%\DalgaIsik` altındaki JSON dosyaları |
| `TusAlgilama` | Ham Girdi ile tuş konumu; klavye kancası yok, basışlar kaydedilmez |
| `AnaPencere`, `AnaModel`, `KlavyeOnizleme` | WPF arayüzü |

`DalgaIsik.Cekirdek` arayüz ve Windows'tan bağımsızdır; `DalgaIsik` WPF uygulaması ve Windows bağlantılarını içerir.

## Gizlilik ve güvenlik

- İnternete bağlanmaz. OpenRGB ve Razer bağlantıları yalnızca bu bilgisayarın içindedir (localhost).
- Yönetici izni istemez. Windows ile başlatma kaydı yalnızca siz açarsanız yazılır.
- EXE dijital olarak imzalı değildir; Windows SmartScreen ilk açılışta uyarı gösterebilir.
