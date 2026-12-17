; ====================================
; The VizArchitect Windows installer. builders/build-win-x64.sh compiles it with
; makensis and passes every value in ALL_CAPS below as a -D define.
;
; It installs for the current user only, so it never asks for admin rights:
;   - both apps into %LOCALAPPDATA%\Programs\VizArchitect
;   - a Start menu shortcut to the desktop app
;   - the CLI's folder on the user's PATH
;   - the desktop app as the opener of .vas and .vap files
;   - an uninstaller, listed in Windows' installed apps
; ====================================

Unicode true
ManifestDPIAware true
RequestExecutionLevel user
SetCompressor /SOLID lzma

!include MUI2.nsh
!include LogicLib.nsh
!include FileFunc.nsh
!include StrFunc.nsh
!include WinMessages.nsh

${Using:StrFunc} StrStr
${Using:StrFunc} UnStrRep

!define DESKTOP_DIR "$INSTDIR\desktop"
!define CLI_DIR "$INSTDIR\cli"
!define DESKTOP_EXE "${DESKTOP_DIR}\${DESKTOP_EXE_NAME}"
!define INSTALLED_ICON "$INSTDIR\${ICON_FILE_NAME}"
!define UNINSTALLER "$INSTDIR\uninstall.exe"
!define START_MENU_SHORTCUT "$SMPROGRAMS\${PRODUCT_NAME}.lnk"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${PRODUCT_NAME}"
!define CLASSES_KEY "Software\Classes"
!define ENVIRONMENT_KEY "Environment"
!define PATH_VALUE "Path"
!define SETTING_CHANGE_TIMEOUT_MS 5000

; Tells Explorer that file associations changed, so .vas and .vap files get
; their icon without a sign-out.
!define SHCNE_ASSOCCHANGED 0x08000000

Name "${PRODUCT_NAME}"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\${PRODUCT_NAME}"
BrandingText "${PRODUCT_NAME} ${VERSION}"

VIProductVersion "${FILE_VERSION}"
VIAddVersionKey "ProductName" "${PRODUCT_NAME}"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileVersion" "${FILE_VERSION}"
VIAddVersionKey "CompanyName" "${PUBLISHER}"
VIAddVersionKey "FileDescription" "${PRODUCT_NAME} installer"
VIAddVersionKey "LegalCopyright" "${PUBLISHER}"

!define MUI_ICON "${ICON_FILE}"
!define MUI_UNICON "${ICON_FILE}"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "${DESKTOP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Start ${PRODUCT_NAME}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"

; ------------------------------------
; Install
; ------------------------------------

Section "Install"
  Call InstallFiles
  Call WriteStartMenuShortcut
  Call RegisterFileTypes
  Call AddCliToPath
  Call WriteUninstaller
SectionEnd

; The old app folders are removed first, so files a newer version no longer
; ships don't stay behind. Symbol and API-doc files aren't needed to run.
Function InstallFiles
  RMDir /r "${DESKTOP_DIR}"
  RMDir /r "${CLI_DIR}"

  SetOutPath "${DESKTOP_DIR}"
  File /r /x *.pdb /x *.xml "${SOURCE_DIR}/desktop/*.*"

  SetOutPath "${CLI_DIR}"
  File /r /x *.pdb /x *.xml "${SOURCE_DIR}/cli/*.*"

  SetOutPath "$INSTDIR"
  File "${ICON_FILE}"
FunctionEnd

Function WriteStartMenuShortcut
  CreateShortcut "${START_MENU_SHORTCUT}" "${DESKTOP_EXE}" "" "${INSTALLED_ICON}"
FunctionEnd

!macro RegisterFileType EXTENSION PROG_ID DESCRIPTION
  WriteRegStr HKCU "${CLASSES_KEY}\.${EXTENSION}" "" "${PROG_ID}"
  WriteRegStr HKCU "${CLASSES_KEY}\${PROG_ID}" "" "${DESCRIPTION}"
  WriteRegStr HKCU "${CLASSES_KEY}\${PROG_ID}\DefaultIcon" "" "${INSTALLED_ICON}"
  WriteRegStr HKCU "${CLASSES_KEY}\${PROG_ID}\shell\open\command" "" '"${DESKTOP_EXE}" "%1"'
!macroend

Function RegisterFileTypes
  !insertmacro RegisterFileType "${SYSTEM_FILE_EXTENSION}" "${SYSTEM_PROG_ID}" "${PRODUCT_NAME} system"
  !insertmacro RegisterFileType "${PLAN_FILE_EXTENSION}" "${PLAN_PROG_ID}" "${PRODUCT_NAME} plan"
  System::Call 'shell32::SHChangeNotify(i ${SHCNE_ASSOCCHANGED}, i 0, p 0, p 0)'
FunctionEnd

; NSIS strings hold at most NSIS_MAX_STRLEN characters, and a longer PATH reads
; back cut short. Writing that back would lose the rest of the user's PATH, so
; a PATH too long to hold safely is left alone and the user is told.
Function AddCliToPath
  ReadRegStr $0 HKCU "${ENVIRONMENT_KEY}" "${PATH_VALUE}"

  StrLen $1 "$0;${CLI_DIR};"
  ${If} $1 >= ${NSIS_MAX_STRLEN}
    DetailPrint "Your PATH is too long to change safely. Add ${CLI_DIR} to it to use the vizarchitect command."
    Return
  ${EndIf}

  ${StrStr} $2 ";$0;" ";${CLI_DIR};"
  ${If} $2 != ""
    Return
  ${EndIf}

  ${If} $0 == ""
    StrCpy $0 "${CLI_DIR}"
  ${Else}
    StrCpy $0 "$0;${CLI_DIR}"
  ${EndIf}

  ; Expandable, so entries like %USERPROFILE%\bin keep working.
  WriteRegExpandStr HKCU "${ENVIRONMENT_KEY}" "${PATH_VALUE}" "$0"
  SendMessage ${HWND_BROADCAST} ${WM_SETTINGCHANGE} 0 "STR:${ENVIRONMENT_KEY}" /TIMEOUT=${SETTING_CHANGE_TIMEOUT_MS}
FunctionEnd

Function WriteUninstaller
  WriteUninstaller "${UNINSTALLER}"

  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${PRODUCT_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "${PUBLISHER}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "URLInfoAbout" "${HOMEPAGE_URL}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "${INSTALLED_ICON}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"${UNINSTALLER}"'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" $0
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
FunctionEnd

; ------------------------------------
; Uninstall
; ------------------------------------

Section "Uninstall"
  Call un.RemoveCliFromPath
  Call un.UnregisterFileTypes
  Delete "${START_MENU_SHORTCUT}"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
  Call un.RemoveFiles
SectionEnd

; Only the folders and files the installer made are removed, never the whole
; install folder, so nothing the user put there is lost.
Function un.RemoveFiles
  RMDir /r "${DESKTOP_DIR}"
  RMDir /r "${CLI_DIR}"
  Delete "${INSTALLED_ICON}"
  Delete "${UNINSTALLER}"
  RMDir "$INSTDIR"
FunctionEnd

; An extension is only let go of if it still opens with this app; another app
; may have claimed it since.
!macro UnregisterFileType EXTENSION PROG_ID
  ReadRegStr $0 HKCU "${CLASSES_KEY}\.${EXTENSION}" ""
  ${If} $0 == "${PROG_ID}"
    DeleteRegKey HKCU "${CLASSES_KEY}\.${EXTENSION}"
  ${EndIf}
  DeleteRegKey HKCU "${CLASSES_KEY}\${PROG_ID}"
!macroend

Function un.UnregisterFileTypes
  !insertmacro UnregisterFileType "${SYSTEM_FILE_EXTENSION}" "${SYSTEM_PROG_ID}"
  !insertmacro UnregisterFileType "${PLAN_FILE_EXTENSION}" "${PLAN_PROG_ID}"
  System::Call 'shell32::SHChangeNotify(i ${SHCNE_ASSOCCHANGED}, i 0, p 0, p 0)'
FunctionEnd

; The PATH is wrapped in ";" on both ends so the CLI's folder matches as a whole
; entry wherever it sits, then the wrapping is taken off again.
Function un.RemoveCliFromPath
  ReadRegStr $0 HKCU "${ENVIRONMENT_KEY}" "${PATH_VALUE}"

  StrLen $1 $0
  IntOp $1 $1 + 2
  ${If} $1 >= ${NSIS_MAX_STRLEN}
    DetailPrint "Your PATH is too long to change safely. Remove ${CLI_DIR} from it yourself."
    Return
  ${EndIf}

  ${UnStrRep} $2 ";$0;" ";${CLI_DIR};" ";"
  StrCpy $2 $2 "" 1
  StrCpy $2 $2 -1

  ${If} $2 == $0
    Return
  ${EndIf}

  ${If} $2 == ""
    DeleteRegValue HKCU "${ENVIRONMENT_KEY}" "${PATH_VALUE}"
  ${Else}
    WriteRegExpandStr HKCU "${ENVIRONMENT_KEY}" "${PATH_VALUE}" "$2"
  ${EndIf}

  SendMessage ${HWND_BROADCAST} ${WM_SETTINGCHANGE} 0 "STR:${ENVIRONMENT_KEY}" /TIMEOUT=${SETTING_CHANGE_TIMEOUT_MS}
FunctionEnd
