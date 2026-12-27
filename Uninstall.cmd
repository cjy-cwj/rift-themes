@echo off
setlocal EnableExtensions
pushd "%~dp0" || exit /b 1
call Build.cmd
if errorlevel 1 (
  echo Could not compile Rift Themes. No settings have been changed.
  pause
  popd
  exit /b 1
)
start "" /wait "build\RiftThemes.exe" --uninstall %*
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
