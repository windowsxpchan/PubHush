@echo off
rem Builds dist\PubHush.exe with the C# compiler that ships with Windows. Nothing to install.
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /warnaserror+ ^
  /win32icon:assets\icon.ico /win32manifest:src\app.manifest ^
  /resource:assets\logo.png,PubHush.logo.png ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /out:dist\PubHush.exe src\Patcher.cs src\Program.cs
exit /b %ERRORLEVEL%
