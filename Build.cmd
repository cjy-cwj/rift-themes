@echo off
setlocal EnableExtensions
pushd "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" (
  echo Windows x64 and .NET Framework 4.8 are required.
  popd
  exit /b 1
)
if not exist "build" mkdir "build"
"%FX%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /lib:"%FX%\WPF" /r:WindowsBase.dll /r:PresentationFramework.dll /r:PresentationCore.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /resource:windows\Studio.xaml,Rift.Studio.xaml /win32manifest:windows\Rift.manifest /win32icon:windows\rift.ico /out:build\RiftThemes.exe windows\*.cs
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
