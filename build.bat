@echo off
rem Window2Desktop Tray Controller (W2D Tray Controller) - Build-Skript
rem Kompiliert dist\W2DTrayController.exe mit dem in Windows enthaltenen C#-Compiler (kein SDK noetig).
rem Aufruf "build.bat ci" = ohne Pause.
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

"%CSC%" /nologo /codepage:65001 /target:winexe /optimize /out:dist\W2DTrayController.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll %RES% src\W2DTrayController.cs
if errorlevel 1 (
  echo.
  echo Fehler beim Kompilieren.
  goto :fail
)
echo.
echo Fertig: dist\W2DTrayController.exe
if /i not "%~1"=="ci" pause
exit /b 0

:fail
if /i not "%~1"=="ci" pause
exit /b 1
