@echo off
setlocal
if exist "%LOCALAPPDATA%\RiftThemes\app\RiftThemes.exe" (
  start "" "%LOCALAPPDATA%\RiftThemes\app\RiftThemes.exe" --preview
) else (
  echo Run Install.cmd first.
  pause
)
