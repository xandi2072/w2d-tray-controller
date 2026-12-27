@echo off
rem Window2Desktop Tray Controller (W2D Tray Controller) - Build-Skript
rem Kompiliert dist\W2DTrayController.exe mit dem in Windows enthaltenen C#-Compiler (kein SDK noetig)
rem und baut - falls Inno Setup 7 oder 6 installiert ist - zusaetzlich den Installer.
rem Aufruf "build.bat ci" = ohne Installer und ohne Pause (fuer GitHub Actions).
setlocal
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo C#-Compiler nicht gefunden. .NET Framework 4.x fehlt.
  goto :fail
)

taskkill /im W2DTrayController.exe /f >nul 2>&1
taskkill /im W2DController.exe /f >nul 2>&1
taskkill /im DesktopWerfer.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul

if not exist dist mkdir dist

rem Alle Sprachdateien aus lang\ in die EXE einbauen
set "RES="
for %%F in (lang\*.lang) do call set "RES=%%RES%% /resource:lang\%%~nxF,lang.%%~nxF"
set "RES=%RES% /resource:assets\FluentIcons.ttf,FluentIcons.ttf /resource:LICENSE,LICENSE /resource:THIRD-PARTY-NOTICES.txt,THIRD-PARTY-NOTICES.txt"

rem Programmsymbol: fehlt assets\app.ico, erzeugt das Programm es selbst aus seinem Logo (erst ohne Symbol bauen)
if not exist assets\app.ico (
  "%CSC%" /nologo /codepage:65001 /target:winexe /optimize /out:dist\W2DTrayController.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll %RES% src\W2DTrayController.cs
  if errorlevel 1 goto :compilefail
  dist\W2DTrayController.exe --write-icon assets\app.ico
  if not exist assets\app.ico (
    echo Programmsymbol konnte nicht erzeugt werden.
    goto :fail
  )
)

"%CSC%" /nologo /codepage:65001 /target:winexe /optimize /win32icon:assets\app.ico /out:dist\W2DTrayController.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll %RES% src\W2DTrayController.cs
if errorlevel 1 goto :compilefail
echo.
echo Fertig: dist\W2DTrayController.exe

if /i "%~1"=="ci" exit /b 0

rem ---- Installer (optional, braucht Inno Setup 7 oder 6: https://jrsoftware.org/isinfo.php) ----
set "ISCC="
for %%P in ("%ProgramFiles%\Inno Setup 7" "%ProgramFiles(x86)%\Inno Setup 7" "%LocalAppData%\Programs\Inno Setup 7" "%ProgramFiles(x86)%\Inno Setup 6" "%ProgramFiles%\Inno Setup 6" "%LocalAppData%\Programs\Inno Setup 6") do (
  if not defined ISCC if exist "%%~P\ISCC.exe" set "ISCC=%%~P\ISCC.exe"
)
if not defined ISCC for /f "delims=" %%I in ('where ISCC.exe 2^>nul') do if not defined ISCC set "ISCC=%%I"
rem Sonst: Installationsordner aus der Registry ("Programme deinstallieren"), egal wohin Inno Setup installiert wurde
if not defined ISCC for %%R in ("HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" "HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" "HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall") do (
  for /f "delims=" %%K in ('reg query %%R /k /f "Inno Setup" 2^>nul ^| findstr /i "_is1"') do (
    for /f "tokens=2,*" %%A in ('reg query "%%K" /v InstallLocation 2^>nul ^| findstr /i "InstallLocation"') do (
      if not defined ISCC if exist "%%B\ISCC.exe" set "ISCC=%%B\ISCC.exe"
    )
  )
)
if not defined ISCC set "ISCC=nicht-gefunden"
if exist "%ISCC%" (
  "%ISCC%" /Q installer\W2DTrayController.iss
  if errorlevel 1 (
    echo Fehler beim Erstellen des Installers.
    goto :fail
  )
  echo Installer: dist\W2DTrayController-Setup-*.exe
) else (
  echo Hinweis: Inno Setup nicht gefunden - Installer wird uebersprungen.
  echo Gesucht: Program Files, Program Files ^(x86^), LocalAppData\Programs, PATH und Registry.
)
pause
exit /b 0

:compilefail
echo.
echo Fehler beim Kompilieren.

:fail
if /i not "%~1"=="ci" pause
exit /b 1
