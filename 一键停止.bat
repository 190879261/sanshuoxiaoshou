@echo off
rem Stops the processes listening on ports 6600 / 6601 (see stop.ps1).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0stop.ps1"
pause
