@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo csc.exe nicht gefunden.
  exit /b 1
)
if not exist "%~dp0..\dist" mkdir "%~dp0..\dist"
"%CSC%" /nologo /target:exe /out:"%~dp0..\dist\DDJSX-USB-Power.exe" "%~dp0DDJSX-USB-Power.cs"
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:winexe /out:"%~dp0..\dist\DDJSX-V2-Control.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "%~dp0DDJSX-V2-Control.cs"
if errorlevel 1 exit /b 1

if exist "%~dp0..\dist\DDJ-SX_Updater_V2.jar" (
  "%CSC%" /nologo /target:winexe /out:"%~dp0..\dist\DDJSX-V2-Updater.exe" /win32icon:"%~dp0app.ico" /win32manifest:"%~dp0app.manifest" /resource:"%~dp0..\dist\DDJ-SX_Updater_V2.jar",DDJSXUpdaterV2.jar /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "%~dp0DDJSX-V2-Updater.cs"
  if errorlevel 1 exit /b 1
) else (
  echo Hinweis: dist\DDJ-SX_Updater_V2.jar fehlt, DDJSX-V2-Updater.exe wird nicht gebaut.
)

echo Fertig: %~dp0..\dist
endlocal
