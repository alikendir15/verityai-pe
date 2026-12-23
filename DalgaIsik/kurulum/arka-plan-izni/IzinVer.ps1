# Dalga Işık'ı, Windows Dinamik Aydınlatma'nın arka plan ışık denetimi listesine ekler.
# Yalnızca bu kullanıcı için kayıt yapar; sistem ayarlarını kendisi değiştirmez.
# Geri almak için: .\IzinVer.ps1 -Kaldir
param([switch]$Kaldir)
$ErrorActionPreference = 'Stop'
$kok = Split-Path $PSScriptRoot
$isaret = Join-Path $PSScriptRoot 'kayitli.txt'

if ($Kaldir) {
    Get-AppxPackage AliKendir.DalgaIsik | Remove-AppxPackage
    Remove-Item $isaret, (Join-Path $kok 'AppxManifest.xml') -ErrorAction SilentlyContinue
    Write-Host 'Arka plan izni kaldırıldı.'
    return
}
if ([Environment]::OSVersion.Version.Build -lt 22621) {
    Write-Host 'Bu özellik Windows 11 22H2 veya daha yeni bir sürüm gerektirir.' -ForegroundColor Yellow
    return
}
$gelistirici = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock' -ErrorAction SilentlyContinue
if ($gelistirici.AllowDevelopmentWithoutDevLicense -ne 1) {
    Write-Host 'Paket imzasız olduğu için Windows Geliştirici Modu gereklidir.' -ForegroundColor Yellow
    Write-Host 'Kabul ediyorsanız Ayarlar uygulamasında "Geliştirici Modu"nu arayıp açın, sonra bu betiği yeniden çalıştırın.'
    return
}
try {
    Copy-Item (Join-Path $PSScriptRoot 'AppxManifest.xml') $kok -Force
    Add-AppxPackage -Register (Join-Path $kok 'AppxManifest.xml')
    Set-Content $isaret 'Paket kimliği kayıtlı.' -Encoding UTF8
    Write-Host 'Tamam. Açık olan Dalga Işık''tan çıkın ve Başlat menüsünden "Dalga Işık (arka plan izinli)" öğesini açın.' -ForegroundColor Green
    Write-Host 'Ardından Ayarlar > Kişiselleştirme > Dinamik Aydınlatma > Arka plan ışık denetimi bölümünde Dalga Işık''ı en üste taşıyın.'
} catch {
    Write-Host "Kayıt yapılamadı: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
