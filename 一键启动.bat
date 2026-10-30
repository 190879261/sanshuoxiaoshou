@echo off
rem One-click launcher: backend(6600) + frontend(6601), then opens browser.
rem All logic lives in start.ps1 (Chinese UI).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start.ps1"
pause
