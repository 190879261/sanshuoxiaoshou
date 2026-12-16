@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
title 三硕销售平台 - 一键启动
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0start.ps1"
echo.
echo 服务已在新窗口启动，本窗口可关闭。
pause