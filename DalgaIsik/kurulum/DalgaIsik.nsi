; Dalgora kurulumu. Derlemek için: makensis -INPUTCHARSET UTF8 kurulum/DalgaIsik.nsi
Unicode true
!include MUI2.nsh
!include FileFunc.nsh

!define SURUM "1.2.0"
!define KALDIR "Software\Microsoft\Windows\CurrentVersion\Uninstall\DalgaIsik"

Name "Dalgora"
BrandingText "Dalgora ${SURUM}"
OutFile "..\dagitim\Dalgora-Kurulum-${SURUM}.exe"
InstallDir "$LOCALAPPDATA\Programs\Dalgora"
InstallDirRegKey HKCU "${KALDIR}" "InstallLocation"
; Yalnızca bu kullanıcı için kurulur; yönetici izni istenmez.
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestDPIAware true
VIProductVersion "${SURUM}.0"
VIAddVersionKey "ProductName" "Dalgora"
VIAddVersionKey "CompanyName" "Ali Kendir"
VIAddVersionKey "FileDescription" "Dalgora Kurulumu"
VIAddVersionKey "FileVersion" "${SURUM}"
VIAddVersionKey "LegalCopyright" "© 2026 Ali Kendir"

!define MUI_ICON "..\src\DalgaIsik\Varliklar\DalgaIsik.ico"
!define MUI_UNICON "..\src\DalgaIsik\Varliklar\DalgaIsik.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEFINISHPAGE_BITMAP "yan.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "yan.bmp"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "ust.bmp"
!define MUI_WELCOMEPAGE_TITLE "Dalgora'ya hoş geldiniz"
!define MUI_WELCOMEPAGE_TEXT "Bu sihirbaz Dalgora'yı bilgisayarınıza kuracak.$\r$\n$\r$\nKurulum bir dakikadan kısa sürer ve yönetici izni gerektirmez.$\r$\n$\r$\nDevam etmek için İleri'ye tıklayın."
!define MUI_COMPONENTSPAGE_SMALLDESC
!define MUI_FINISHPAGE_TITLE "Kurulum tamamlandı"
!define MUI_FINISHPAGE_TEXT "Dalgora kullanıma hazır.$\r$\n$\r$\nİstediğiniz an Ctrl + Alt + D tuşlarıyla açabilirsiniz."
!define MUI_FINISHPAGE_RUN_TEXT "Dalgora'yı şimdi aç"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Dalgora.exe"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Turkish"

; Uygulama açıkken dosyası yazılamaz; zorla kapatmak yerine kullanıcıdan kapatması istenir.
!macro ACIKMI DOSYA
  !define N ${__LINE__}
  yeniden_${N}:
  IfFileExists "$INSTDIR\${DOSYA}" 0 tamam_${N}
  ClearErrors
  FileOpen $0 "$INSTDIR\${DOSYA}" a
  IfErrors 0 kapat_${N}
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Uygulama şu an açık.$\r$\n$\r$\nSistem tepsisindeki simgeye sağ tıklayıp Çıkış'ı seçin, ardından yeniden deneyin." /SD IDCANCEL IDRETRY yeniden_${N}
    SetErrorLevel 2
    Abort
  kapat_${N}:
  FileClose $0
  tamam_${N}:
  !undef N
!macroend

Section "Dalgora (gerekli)" SecUygulama
  SectionIn RO
  !insertmacro ACIKMI "Dalgora.exe"
  ; 1.0.0 sürümü "Dalga Işık" adıyla kuruluyordu; aynı klasörde yenisiyle değiştirilir, profiller korunur.
  !insertmacro ACIKMI "DalgaIsik.exe"
  Delete "$INSTDIR\DalgaIsik.exe"
  Delete "$SMPROGRAMS\Dalga Işık.lnk"
  ReadRegStr $0 HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "DalgaIsik"
  StrCmp $0 "" +2
    WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "DalgaIsik" '"$INSTDIR\Dalgora.exe" --tepsi'
  SetOutPath "$INSTDIR"
  File "..\dagitim\uygulama\Dalgora.exe"
  File "..\README.md"
  SetOutPath "$INSTDIR\ArkaPlanIzni"
  File /r "arka-plan-izni\*.*"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Kaldir.exe"
  ; Kısayol tuşunu Windows'un kendisi dinler; uygulama kapalıyken de çalışır.
  CreateShortCut "$SMPROGRAMS\Dalgora.lnk" "$INSTDIR\Dalgora.exe" "" "" 0 SW_SHOWNORMAL CONTROL|ALT|D "Klavye aydınlatma"
  WriteRegStr HKCU "${KALDIR}" "DisplayName" "Dalgora"
  WriteRegStr HKCU "${KALDIR}" "DisplayVersion" "${SURUM}"
  WriteRegStr HKCU "${KALDIR}" "Publisher" "Ali Kendir"
  WriteRegStr HKCU "${KALDIR}" "DisplayIcon" "$INSTDIR\Dalgora.exe"
  WriteRegStr HKCU "${KALDIR}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KALDIR}" "UninstallString" '"$INSTDIR\Kaldir.exe"'
  WriteRegDWORD HKCU "${KALDIR}" "NoModify" 1
  WriteRegDWORD HKCU "${KALDIR}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${KALDIR}" "EstimatedSize" $0
SectionEnd

Section "Masaüstü kısayolu" SecMasaustu
  CreateShortCut "$DESKTOP\Dalgora.lnk" "$INSTDIR\Dalgora.exe"
SectionEnd

; Kullanıcı seçmedikçe başlangıç ayarına dokunulmaz.
Section /o "Windows ile birlikte başlat" SecBaslangic
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "DalgaIsik" '"$INSTDIR\Dalgora.exe" --tepsi'
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecUygulama} "Uygulama dosyaları ve Başlat menüsü kısayolu. Ctrl + Alt + D ile açılır."
  !insertmacro MUI_DESCRIPTION_TEXT ${SecMasaustu} "Masaüstüne Dalgora simgesi ekler."
  !insertmacro MUI_DESCRIPTION_TEXT ${SecBaslangic} "Oturum açtığınızda ışığı sistem tepsisinde başlatır. Sonradan Ayarlar'dan değiştirebilirsiniz."
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  !insertmacro ACIKMI "Dalgora.exe"
  IfFileExists "$INSTDIR\ArkaPlanIzni\kayitli.txt" 0 +2
    nsExec::Exec 'powershell -NoProfile -Command "Get-AppxPackage AliKendir.DalgaIsik | Remove-AppxPackage"'
  Delete "$INSTDIR\Dalgora.exe"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\AppxManifest.xml"
  Delete "$INSTDIR\Kaldir.exe"
  Delete "$INSTDIR\ArkaPlanIzni\*.*"
  RMDir "$INSTDIR\ArkaPlanIzni"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\Dalgora.lnk"
  Delete "$DESKTOP\Dalgora.lnk"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "DalgaIsik"
  DeleteRegKey HKCU "${KALDIR}"
  MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "Kayıtlı profilleriniz ve ayarlarınız da silinsin mi?" /SD IDNO IDNO son
    Delete "$APPDATA\DalgaIsik\ayarlar.json*"
    Delete "$APPDATA\DalgaIsik\profiller.json*"
    Delete "$APPDATA\DalgaIsik\hata.txt"
    RMDir "$APPDATA\DalgaIsik"
  son:
SectionEnd
