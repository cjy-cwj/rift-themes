@echo off
setlocal EnableExtensions
pushd "%~dp0" || exit /b 1
call Build.cmd
if errorlevel 1 goto fail
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "SCRATCH=build\tests-%RANDOM%-%RANDOM%"
"%FX%\csc.exe" /nologo /platform:x64 /optimize+ /codepage:65001 /lib:"%FX%\WPF" /r:WindowsBase.dll /r:PresentationFramework.dll /r:PresentationCore.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /resource:windows\Studio.xaml,Rift.Studio.xaml /win32manifest:windows\Rift.manifest /main:PackageTests /out:build\RiftTests.exe tests\*.cs windows\*.cs
if errorlevel 1 goto fail
"build\RiftTests.exe" . "%SCRATCH%"
if not "%errorlevel%"=="0" goto fail
where.exe node >nul 2>&1
if not errorlevel 1 (
  node --check "%SCRATCH%\client.js"
  if errorlevel 1 goto fail
  echo DSH client syntax OK
)
popd
exit /b 0
:fail
popd
exit /b 1
