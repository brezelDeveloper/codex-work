@echo off
setlocal
pushd "%~dp0" || exit /b 1
if exist "VideoNote.exe" goto play
set "net=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
"%net%\csc.exe" /nologo /target:winexe /platform:anycpu /codepage:65001 /out:VideoNote.exe /lib:"%net%\WPF" /reference:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll VideoNote.cs
if errorlevel 1 (
    echo Could not build VideoNote. Check .NET Framework 4.x and folder write permissions.
    pause
    exit /b 1
)
:play
start "" "VideoNote.exe"
popd
