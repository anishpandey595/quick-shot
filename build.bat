@echo off
setlocal
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo Error: .NET Framework C# compiler not found at %CSC%
    exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:quickshot.ico /out:QuickShot.exe QuickShot.cs /r:System.Windows.Forms.dll /r:System.Drawing.dll
if errorlevel 1 exit /b 1
echo Built QuickShot.exe successfully.
