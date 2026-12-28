@echo off
cd /d "%~dp0"
taskkill /IM FLUX.exe /F >nul 2>&1
where pwsh >nul 2>&1 || (echo Pasang PowerShell 7 dulu: winget install Microsoft.PowerShell & pause & exit /b 1)
pwsh -NoProfile -ExecutionPolicy Bypass -File build\build-installer.ps1
if errorlevel 1 (echo GAGAL di installer Windows. Salin pesan error di atas. & pause & exit /b 1)
pwsh -NoProfile -ExecutionPolicy Bypass -File build\build-others.ps1
if errorlevel 1 (echo GAGAL di Linux/macOS. Installer Windows sudah jadi di folder Releases.) else (echo Semua installer ada di folder Releases.)
pause
