﻿﻿﻿﻿﻿﻿﻿# ============================================================
#  一键启动 - 三硕销售平台（后端 6600 + 前端 6601）
#  双击「一键启动.bat」运行本脚本；服务日志在 logs\ 目录
# ============================================================
$ErrorActionPreference = 'Continue'
$root       = $PSScriptRoot
$apiProject = Join-Path $root 'salemanager-api\MyFurionApi.Web.Entry\MyFurionApi.Web.Entry.csproj'
$webRoot    = Join-Path $root 'salemanager-om-new'
$pnpm       = 'D:\tools\nodejs\pnpm.cmd'

$logDir = Join-Path $root 'logs'
if (-not (Test-Path $logDir)) { New-Item -ItemType Directory -Path $logDir | Out-Null }

function Test-PortListening([int]$port) {
    foreach ($line in (netstat -ano)) {
        if ($line -match ":$port\s.*LISTENING") { return $true }
    }
    return $false
}

Write-Host '=============================================' -ForegroundColor Cyan
Write-Host '          三硕销售平台 一键启动' -ForegroundColor Cyan
Write-Host '=============================================' -ForegroundColor Cyan

# ---------- 1. 后端 ----------
if (Test-PortListening 6600) {
    Write-Host '[后端] 端口 6600 已有服务在运行，跳过启动（例如已在 VS 中 F5）' -ForegroundColor Yellow
} else {
    Write-Host '[后端] 正在新窗口启动（dotnet run，端口 6600）...'
    $beLog = Join-Path $logDir 'backend.log'
    $beCmd = "dotnet run --project '$apiProject' --urls http://localhost:6600 2>&1 | Tee-Object -FilePath '$beLog'"
    Start-Process powershell -ArgumentList @('-NoExit', '-NoProfile', '-Command', $beCmd) | Out-Null
}

# ---------- 2. 前端 ----------
if (Test-PortListening 6601) {
    Write-Host '[前端] 端口 6601 已有服务在运行，跳过启动' -ForegroundColor Yellow
} else {
    Write-Host '[前端] 清理 Vite 缓存...'
    $viteCache1 = Join-Path $webRoot 'node_modules\.vite'
    $viteCache2 = Join-Path $webRoot 'apps\app1\node_modules\.vite'
    foreach ($d in @($viteCache1, $viteCache2)) {
        if (Test-Path $d) { Remove-Item -Recurse -Force $d -ErrorAction SilentlyContinue }
    }

    Write-Host '[前端] 正在新窗口启动（pnpm --filter app1，端口 6601）...'
    $feLog = Join-Path $logDir 'frontend.log'
    $feCmd = "Set-Location '$webRoot'; & '$pnpm' --filter app1 run dev 2>&1 | Tee-Object -FilePath '$feLog'"
    Start-Process powershell -ArgumentList @('-NoExit', '-NoProfile', '-Command', $feCmd) | Out-Null
}

# ---------- 3. 等待前端就绪并打开浏览器 ----------
Write-Host '[等待] 前端编译中（首次约 25 秒），最多等待 40 秒...'
$ready = $false
for ($i = 1; $i -le 40; $i++) {
    Start-Sleep -Seconds 1
    try {
        $resp = Invoke-WebRequest -Uri 'http://localhost:6601/' -UseBasicParsing -TimeoutSec 2
        if ($resp.StatusCode -eq 200) { $ready = $true; break }
    } catch { }
}

if ($ready) {
    if (-not (Test-PortListening 6601)) {
        # 前端刚被外部停掉的情况：不重复打开浏览器
        Write-Host '[提示] 前端刚启动后又退出，请查看 logs\frontend.log' -ForegroundColor Yellow
        exit
    }
    Start-Process 'http://localhost:6601/#/login?forceLogin=1'
    Write-Host '[完成] 前端已就绪，浏览器已打开 http://localhost:6601/#/login?forceLogin=1' -ForegroundColor Green
} else {
    Write-Host '[提示] 前端尚未就绪，请稍后手动访问 http://localhost:6601（日志：logs\frontend.log）' -ForegroundColor Yellow
}

Write-Host ''
Write-Host '  前端地址 : http://localhost:6601'
Write-Host '  后端文档 : http://localhost:6600/doc/index.html'
Write-Host '  登录账号 : 13000000000 / 000 （需先完成数据库初始化）'
Write-Host '  运行日志 : logs\backend.log / logs\frontend.log'
Write-Host ''
Write-Host '  停止服务：运行「一键停止.bat」，或直接关闭两个服务窗口'