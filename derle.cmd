@echo off
rem Mikrofon Secici'yi Windows'un kendi C# derleyicisiyle derler (ek kurulum gerekmez).
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /out:MikrofonSecici.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll MikrofonSecici.cs Hoparlor.cs UygulamaMikrofonu.cs Baslangic.cs
if errorlevel 1 (echo Derleme basarisiz. & exit /b 1)
echo Tamam: MikrofonSecici.exe
