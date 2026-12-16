# ============================================================
#  一键启动 - 三硕销售平台
#  后端 .NET(Furion)  -> http://localhost:6600
#  前端 Vue3 + Vite   -> http://localhost:6601
#  双击「一键启动.bat」运行本脚本；服务日志输出到 logs\ 目录
# ============================================================
$ErrorActionPreference = 'Continue'
$root         = $PSScriptRoot
$apiProject   = Join-Path $root 'salemanager-api\MyFurionApi.Web.Entry\MyFurionApi.Web.Entry.csproj'
$webRoot      = Join-Path $root 'salemanager-om-new'
$backendPort  = 6600
$frontendPort = 6601
$loginUrl     = "http://localhost:$frontendPort/#/login?forceLogin=1"

# pnpm 优先取 .cmd 包装，避免 PowerShell 执行策略拦截 .ps1 包装
$pnpmCmd = (Get-Command pnpm.cmd -ErrorAction SilentlyContinue).Source
if (-not $pnpmCmd) { $pnpmCmd = (Get-Command pnpm -ErrorAction SilentlyContinue).Source }
if (-not $pnpmCmd) { $pnpmCmd = 'pnpm' }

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

# ---------- 0. 环境检查 ----------
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host '[环境] 未检测到 dotnet，请先安装 .NET 10 SDK' -ForegroundColor Red
    exit 1
}
if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
    Write-Host '[环境] 未检测到 Node.js，请先安装 Node 22+' -ForegroundColor Red
    exit 1
}
if (-not (Get-Command $pnpmCmd -ErrorAction SilentlyContinue)) {
    Write-Host '[环境] 未检测到 pnpm，请先执行：npm i -g pnpm' -ForegroundColor Red
    exit 1
}
if (-not (Test-Path (Join-Path $webRoot 'node_modules'))) {
    Write-Host '[环境] 前端依赖未安装，正在执行 pnpm install（首次较慢）...' -ForegroundColor Yellow
    Push-Location $webRoot
    & $pnpmCmd install
    Pop-Location
}
if (-not (Test-PortListening 3306)) {
    Write-Host '[提示] 未检测到 MySQL(3306)，后端可能无法连接数据库，请先启动 MySQL' -ForegroundColor Yellow
}

# ---------- 1. 后端 ----------
if (Test-PortListening $backendPort) {
    Write-Host "[后端] 端口 $backendPort 已有服务在运行，跳过启动" -ForegroundColor Yellow
} else {
    Write-Host "[后端] 正在新窗口启动（dotnet run -> $backendPort）..."
    $beLog = Join-Path $logDir 'backend.log'
    $beCmd = "Set-Location '$root'; dotnet run --project '$apiProject' --urls http://localhost:$backendPort 2>&1 | Tee-Object -FilePath '$beLog'"
    Start-Process powershell -ArgumentList @('-NoExit', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', $beCmd) | Out-Null
}

# ---------- 2. 前端 ----------
if (Test-PortListening $frontendPort) {
    $alive = $false
    try {
        $resp = Invoke-WebRequest -Uri "http://localhost:$frontendPort/" -UseBasicParsing -TimeoutSec 3
        if ($resp.StatusCode -eq 200) { $alive = $true }
    } catch { }
    if ($alive) {
        Write-Host "[前端] 端口 $frontendPort 已有前端服务在运行，跳过启动" -ForegroundColor Yellow
    } else {
        Write-Host "[前端] 端口 $frontendPort 被占用但无响应，请先运行「一键停止.bat」再重新启动" -ForegroundColor Red
        exit 1
    }
} else {
    # pnpm 的 verifyDepsBeforeRun=prompt 会在无人值守时弹出交互提问并永久阻塞，
    # 先同步依赖，再用环境变量兜底关闭该提问
    Write-Host '[前端] 同步依赖状态（防止 pnpm 交互提问阻塞）...'
    $env:npm_config_verify_deps_before_run = 'false'
    Push-Location $webRoot
    & $pnpmCmd install
    Pop-Location

    Write-Host '[前端] 清理 Vite 缓存...'
    foreach ($d in @((Join-Path $webRoot 'node_modules\.vite'), (Join-Path $webRoot 'apps\app1\node_modules\.vite'))) {
        if (Test-Path $d) { Remove-Item -Recurse -Force $d -ErrorAction SilentlyContinue }
    }

    Write-Host "[前端] 正在新窗口启动（pnpm --filter app1 run dev --strictPort -> $frontendPort）..."
    $feLog = Join-Path $logDir 'frontend.log'
    # --strictPort：端口被占用时直接报错，避免 Vite 静默换到 6602 导致地址错乱
    $feCmd = "Set-Location '$webRoot'; `$env:npm_config_verify_deps_before_run='false'; & '$pnpmCmd' --filter app1 run dev -- --strictPort 2>&1 | Tee-Object -FilePath '$feLog'"
    Start-Process powershell -ArgumentList @('-NoExit', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command', $feCmd) | Out-Null
}

# ---------- 3. 等待前端就绪并打开浏览器 ----------
Write-Host '[等待] 前端编译中（首次约 25 秒），最多等待 60 秒...'
$ready = $false
for ($i = 1; $i -le 60; $i++) {
    Start-Sleep -Seconds 1
    try {
        $resp = Invoke-WebRequest -Uri "http://localhost:$frontendPort/" -UseBasicParsing -TimeoutSec 2
        if ($resp.StatusCode -eq 200) { $ready = $true; break }
    } catch { }
}

if ($ready -and (Test-PortListening $frontendPort)) {
    Start-Process $loginUrl
    Write-Host "[完成] 前端已就绪，浏览器已打开 $loginUrl" -ForegroundColor Green
} elseif ($ready) {
    Write-Host '[提示] 前端刚启动后又退出，请查看 logs\frontend.log' -ForegroundColor Yellow
} else {
    Write-Host "[提示] 前端尚未就绪，请稍后手动访问 http://localhost:$frontendPort（日志：logs\frontend.log）" -ForegroundColor Yellow
}

Write-Host ''
Write-Host "  前端地址 : http://localhost:$frontendPort"
Write-Host "  后端文档 : http://localhost:$backendPort/doc/index.html"
Write-Host '  登录账号 : 13000000000 / 000 （需先完成数据库初始化）'
Write-Host '  运行日志 : logs\backend.log / logs\frontend.log'
Write-Host ''
Write-Host '  停止服务：运行「一键停止.bat」，或直接关闭两个服务窗口'