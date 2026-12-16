@echo off
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist dist mkdir dist
set REFS=/r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll
"%CSC%" /nologo /target:winexe /optimize+ /define:LAUNCHER /win32icon:assets\app.ico /out:dist\ProfileDeck.exe %REFS% src\Program.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:assets\setup.ico /out:dist\ProfileDeckSetup.exe %REFS% src\Program.cs
if errorlevel 1 exit /b 1
