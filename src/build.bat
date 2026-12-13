@echo off
rem Builds ..\ImageView.exe with the .NET Framework compiler included in Windows.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:app.ico /out:..\ImageView.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll ImageView.cs
