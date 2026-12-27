@echo off
setlocal EnableExtensions
pushd "%~dp0.." || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "build" mkdir "build"
"%FX%\csc.exe" /nologo /platform:x64 /optimize+ /codepage:65001 /lib:"%FX%\WPF" /r:WindowsBase.dll /r:PresentationFramework.dll /r:PresentationCore.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:System.Xaml.dll /out:build\Showreel.exe tools\Showreel.cs windows\Art.cs windows\Actor.cs windows\Cinema.cs windows\Layout.cs
if errorlevel 1 (
  popd
  exit /b 1
)
"build\Showreel.exe" %*
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
