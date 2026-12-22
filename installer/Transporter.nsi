Unicode true
!include "MUI2.nsh"
!include "x64.nsh"

!ifndef APP_ROOT
  !define APP_ROOT ".."
!endif

!ifndef APP_VERSION
  !error "Pass APP_VERSION using scripts/Build-Release.ps1."
!endif
!ifndef RUNTIME_LICENSE_DIR
  !define RUNTIME_LICENSE_DIR "licenses"
!endif

Name "Transporter"
OutFile "${APP_ROOT}\artifacts\Transporter-${APP_VERSION}-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Transporter"
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 32
ShowInstDetails show
ShowUninstDetails show
VIProductVersion "${APP_VERSION}.0"
VIAddVersionKey "ProductName" "Transporter"
VIAddVersionKey "FileDescription" "Transporter Setup"
VIAddVersionKey "FileVersion" "${APP_VERSION}.0"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "LegalCopyright" "Transporter"

!define MUI_ICON "${APP_ROOT}\src\assets\Transporter.ico"
!define MUI_UNICON "${APP_ROOT}\src\assets\Transporter.ico"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Install Transporter"
!define MUI_WELCOMEPAGE_TEXT "This will install Transporter for your account and create shortcuts on your desktop and Start menu.$\r$\n$\r$\nClose Transporter before continuing.$\r$\n$\r$\nNo account, administrator access or internet connection is required."
!define MUI_FINISHPAGE_TITLE "Transporter is installed"
!define MUI_FINISHPAGE_TEXT "Open Transporter using the new 3D icon on your desktop or in the Start menu.$\r$\n$\r$\nYou can now delete the setup file from Downloads."
!define MUI_FINISHPAGE_RUN "$INSTDIR\Transporter.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Open Transporter now"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  SetShellVarContext current
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "This version requires 64-bit Windows."
    Abort
  ${EndIf}
  SetRegView 64
FunctionEnd

Function un.onInit
  SetShellVarContext current
  SetRegView 64
  StrCmp $INSTDIR "$LOCALAPPDATA\Programs\Transporter" uninstall_path_ok
  MessageBox MB_ICONSTOP "Cannot uninstall from this location. Remove Transporter using Windows Settings > Apps."
  Abort
uninstall_path_ok:
FunctionEnd

Section "Transporter" SEC_MAIN
  SetOutPath "$INSTDIR"
  SetOverwrite on
  ClearErrors
  File "${APP_ROOT}\release\win-x64\Transporter.exe"
  IfErrors install_error
  File /oname=README.md "${APP_ROOT}\README.en.md"
  File /oname=Transporter-3D.ico "${APP_ROOT}\src\assets\Transporter.ico"
  File /oname=SECURITY.md "${APP_ROOT}\docs\security-review.en.md"
  SetOutPath "$INSTDIR\licenses"
  File "${RUNTIME_LICENSE_DIR}\*"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  ClearErrors
  CreateShortCut "$DESKTOP\Transporter.lnk" "$INSTDIR\Transporter.exe" "" "$INSTDIR\Transporter-3D.ico" 0
  IfErrors shortcut_error
  CreateShortCut "$SMPROGRAMS\Transporter.lnk" "$INSTDIR\Transporter.exe" "" "$INSTDIR\Transporter-3D.ico" 0
  IfErrors shortcut_error
  System::Call 'shell32::SHChangeNotify(i 0x08000000, i 0, p 0, p 0)'
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter" "DisplayName" "Transporter"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter" "DisplayIcon" "$INSTDIR\Transporter.exe,0"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter" "NoRepair" 1
  Goto done
shortcut_error:
  MessageBox MB_ICONSTOP "The application was copied, but a shortcut could not be created. Check desktop permissions, then run Setup again."
  Abort
install_error:
  MessageBox MB_ICONSTOP "The application could not be copied. Close Transporter if it is running, then run Setup again."
  Abort
done:
SectionEnd

Section "Uninstall"
  ClearErrors
  Delete "$INSTDIR\Transporter.exe"
  IfErrors uninstall_error
  Delete "$DESKTOP\Transporter.lnk"
  Delete "$SMPROGRAMS\Transporter.lnk"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\SECURITY.md"
  Delete "$INSTDIR\Transporter-3D.ico"
  Delete "$INSTDIR\README.ar.md"
  Delete "$INSTDIR\SECURITY.ar.md"
  Delete "$INSTDIR\licenses\dotnet-LICENSE.TXT"
  Delete "$INSTDIR\licenses\dotnet-THIRD-PARTY-NOTICES.TXT"
  Delete "$INSTDIR\licenses\windowsdesktop-LICENSE.txt"
  RMDir "$INSTDIR\licenses"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\Transporter"
  Goto uninstall_done
uninstall_error:
  MessageBox MB_ICONSTOP "The application could not be removed. Close Transporter, then try uninstalling again."
  Abort
uninstall_done:
SectionEnd
