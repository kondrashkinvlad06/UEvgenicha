@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0SETUP.ps1"
if errorlevel 1 echo Setup failed. Send the error screenshot.
pause
