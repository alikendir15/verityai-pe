; Dalga Işık kurulumu. Derlemek için: makensis -INPUTCHARSET UTF8 kurulum/DalgaIsik.nsi
Unicode true
!include MUI2.nsh
!include FileFunc.nsh

!define SURUM "1.0.0"
!define KALDIR "Software\Microsoft\Windows\CurrentVersion\Uninstall\DalgaIsik"

Name "Dalga Işık"
OutFile "..\dagitim\DalgaIsik-Kurulum-${SURUM}.exe"
InstallDir "$LOCALAPPDATA\Programs\DalgaIsik"
InstallDirRegKey HKCU "${KALDIR}" "InstallLocation"
; Yalnızca bu kullanıcı için kurulur; yönetici izni istenmez.
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestDPIAware true
VIProductVersion "${SURUM}.0"
VIAddVersionKey "ProductName" "Dalga Işık"
VIAddVersionKey "CompanyName" "Ali Kendir"
VIAddVersionKey "FileDescription" "Dalga Işık Kurulumu"
VIAddVersionKey "FileVersion" "${SURUM}"
VIAddVersionKey "LegalCopyright" "© 2026 Ali Kendir"

!define MUI_ICON "..\src\DalgaIsik\Varliklar\DalgaIsik.ico"
!define MUI_UNICON "..\src\DalgaIsik\Varliklar\DalgaIsik.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\DalgaIsik.exe"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Turkish"

; Uygulama açıkken dosyası yazılamaz; zorla kapatmak yerine kullanıcıdan kapatması istenir.
!macro ACIKMI
  yeniden:
  IfFileExists "$INSTDIR\DalgaIsik.exe" 0 tamam
  ClearErrors
  FileOpen $0 "$INSTDIR\DalgaIsik.exe" a
  IfErrors 0 kapat
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Dalga Işık şu an açık.$\r$\n$\r$\nSistem tepsisindeki simgeye sağ tıklayıp Çıkış'ı seçin, ardından yeniden deneyin." /SD IDCANCEL IDRETRY yeniden
    SetErrorLevel 2
    Abort
  kapat:
  FileClose $0
  tamam:
!macroend

Section
  !insertmacro ACIKMI
  SetOutPath "$INSTDIR"
  File "..\dagitim\uygulama\DalgaIsik.exe"
  File "..\README.md"
  SetOutPath "$INSTDIR\ArkaPlanIzni"
  File /r "arka-plan-izni\*.*"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Kaldir.exe"
  CreateShortCut "$SMPROGRAMS\Dalga Işık.lnk" "$INSTDIR\DalgaIsik.exe"
  WriteRegStr HKCU "${KALDIR}" "DisplayName" "Dalga Işık"
  WriteRegStr HKCU "${KALDIR}" "DisplayVersion" "${SURUM}"
  WriteRegStr HKCU "${KALDIR}" "Publisher" "Ali Kendir"
  WriteRegStr HKCU "${KALDIR}" "DisplayIcon" "$INSTDIR\DalgaIsik.exe"
  WriteRegStr HKCU "${KALDIR}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KALDIR}" "UninstallString" '"$INSTDIR\Kaldir.exe"'
  WriteRegDWORD HKCU "${KALDIR}" "NoModify" 1
  WriteRegDWORD HKCU "${KALDIR}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${KALDIR}" "EstimatedSize" $0
SectionEnd

Section "Uninstall"
  !insertmacro ACIKMI
  IfFileExists "$INSTDIR\ArkaPlanIzni\kayitli.txt" 0 +2
    nsExec::Exec 'powershell -NoProfile -Command "Get-AppxPackage AliKendir.DalgaIsik | Remove-AppxPackage"'
  Delete "$INSTDIR\DalgaIsik.exe"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\AppxManifest.xml"
  Delete "$INSTDIR\Kaldir.exe"
  Delete "$INSTDIR\ArkaPlanIzni\*.*"
  RMDir "$INSTDIR\ArkaPlanIzni"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\Dalga Işık.lnk"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "DalgaIsik"
  DeleteRegKey HKCU "${KALDIR}"
  MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "Kayıtlı profilleriniz ve ayarlarınız da silinsin mi?" /SD IDNO IDNO son
    Delete "$APPDATA\DalgaIsik\ayarlar.json*"
    Delete "$APPDATA\DalgaIsik\profiller.json*"
    Delete "$APPDATA\DalgaIsik\hata.txt"
    RMDir "$APPDATA\DalgaIsik"
  son:
SectionEnd
