@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Launcher.ps1" -Install
if errorlevel 1 exit /b 1
echo Installed. Open NOVA DESK from the Start menu.
pause
