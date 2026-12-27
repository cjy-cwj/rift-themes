@echo off
setlocal EnableExtensions
pushd "%~dp0.." || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "build" mkdir "build"
"%FX%\csc.exe" /nologo /platform:x64 /optimize+ /codepage:65001 /lib:"%FX%\WPF" /r:WindowsBase.dll /r:PresentationFramework.dll /r:PresentationCore.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /resource:windows\Studio.xaml,Rift.Studio.xaml /win32manifest:windows\Rift.manifest /main:StudioPreview /out:build\StudioPreview.exe tools\StudioPreview.cs windows\*.cs
if not "%errorlevel%"=="0" (
  popd
  exit /b 1
)
"build\StudioPreview.exe" %*
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
