﻿﻿﻿# ============================================================
# 三硕销售管理系统 - Windows 本机 Docker 部署脚本
#
# 架构:
#   Windows 本机 : MySQL(已有, 唯一数据源) + api 容器 + web 容器(Nginx)
#   Ubuntu 虚拟机: api 容器 + web 容器(Nginx)  -> 复用同一份镜像与同一个数据库
#
# 前置条件:
#   1. 已安装 Docker Desktop, 并切换为 Linux 容器模式且处于 Running 状态
#   2. MySQL 允许远程连接 (bind-address 不能是 127.0.0.1), 3306 已放行防火墙
#
# 用法 (以管理员身份运行 PowerShell):
#   .\deploy.ps1
#   .\deploy.ps1 -ServerIp 192.168.2.32 -WebPort 8090
# ============================================================

[CmdletBinding()]
param(
    # 本机局域网 IP (写入导出文件的下载地址)
    [string]$ServerIp = "192.168.2.32",
    # 前端访问端口 (8090 避开旧部署占用的 8080)
    [int]$WebPort = 8090,
    # 容器数据目录 (附件 + 日志), 需与 SMB 共享目录一致
    [string]$DataDir = "G:\sale-docker",
    # 本机 MySQL 安装目录 (绿色版解压目录, 内含 bin\mysqld.exe)
    [string]$MySqlHome = "G:\应用\MySQL",
    # 是否重新构建镜像 (改动代码后需要 $true)
    [switch]$Rebuild
)

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

$RepoRoot     = Split-Path $PSScriptRoot -Parent
$ApiProject   = Join-Path $RepoRoot "salemanager-api"
$FrontendRoot = Join-Path $RepoRoot "salemanager-om-new"
$UploadDir    = Join-Path $DataDir "uploads"
$LogDir       = Join-Path $DataDir "logs"
$OldUploads   = Join-Path $ApiProject "MyFurionApi.Web.Entry\wwwroot\uploads"
$ImageTarDir  = Join-Path $PSScriptRoot "images"
$ImageTar     = Join-Path $ImageTarDir "sale-images.tar"

function Write-Step($text) { Write-Host "`n>>> $text" -ForegroundColor Yellow }
function Write-Ok($text)   { Write-Host "    OK  $text" -ForegroundColor Green }
function Write-Warn2($text){ Write-Host "    !!  $text" -ForegroundColor DarkYellow }

Write-Host "==============================================" -ForegroundColor Cyan
Write-Host " 三硕销售管理系统 - Docker 部署 (Windows 本机)" -ForegroundColor Cyan
Write-Host " 入口: http://$ServerIp`:$WebPort" -ForegroundColor Cyan
Write-Host "==============================================" -ForegroundColor Cyan

# ---------- 0. 环境检查 ----------
Write-Step "[1/8] 检查 Docker 环境"
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw "未找到 docker 命令, 请先安装 Docker Desktop 并启动"
}
docker version --format '{{.Server.Version}}' | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "Docker 引擎未运行, 请启动 Docker Desktop 后再执行"
}
Write-Ok "Docker 引擎已运行"

$composeOk = (docker compose version 2>$null)
if ($LASTEXITCODE -ne 0) { throw "docker compose 插件不可用, 请升级 Docker Desktop" }
Write-Ok $composeOk

# ---------- 1. 数据目录 ----------
Write-Step "[2/8] 准备数据目录"
foreach ($d in @($DataDir, $UploadDir, $LogDir, $ImageTarDir)) {
    if (-not (Test-Path $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}
Write-Ok "目录已就绪: $DataDir"

# 迁移旧部署的附件, 避免历史图片打不开 (仅在目标为空时执行)
if ((Test-Path $OldUploads) -and -not (Get-ChildItem $UploadDir -ErrorAction SilentlyContinue)) {
    Write-Host "    发现旧附件目录, 正在迁移到共享目录 (文件多时耗时较长)..." -ForegroundColor DarkYellow
    robocopy $OldUploads $UploadDir /E /NFL /NDL /NJH /NJS /NP | Out-Null
    Write-Ok "附件已迁移: $OldUploads -> $UploadDir"
}
else {
    Write-Ok "跳过附件迁移 (目标已有文件或源目录不存在)"
}

# ---------- 2. SMB 共享 (供 Ubuntu 那套挂载同一个附件目录) ----------
Write-Step "[3/7] 创建 SMB 共享 sale-uploads"
$shareName = "sale-uploads"
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Warn2 "当前不是管理员, 跳过创建共享; 请用管理员身份重跑或手动执行:"
    Write-Host "         New-SmbShare -Name $shareName -Path $UploadDir -FullAccess Everyone"
}
else {
    $share = Get-SmbShare -Name $shareName -ErrorAction SilentlyContinue
    if (-not $share) {
        New-SmbShare -Name $shareName -Path $UploadDir -FullAccess Everyone | Out-Null
        Write-Ok "共享已创建: \\$ServerIp\$shareName -> $UploadDir"
    }
    elseif ($share.Path -ne $UploadDir) {
        Remove-SmbShare -Name $shareName -Force
        New-SmbShare -Name $shareName -Path $UploadDir -FullAccess Everyone | Out-Null
        Write-Ok "共享路径已修正: $UploadDir"
    }
    else {
        Write-Ok "共享已存在: \\$ServerIp\$shareName"
    }
}

# ---------- 3. 防火墙 ----------
Write-Step "[4/8] 放行防火墙端口 (8090 / 445 / 3306)"
if ($isAdmin) {
    foreach ($p in @(@{N="SaleWeb-$WebPort";P=$WebPort}, @{N="SaleSmb-445";P=445}, @{N="SaleMysql-3306";P=3306})) {
        if (-not (Get-NetFirewallRule -DisplayName $p.N -ErrorAction SilentlyContinue)) {
            New-NetFirewallRule -DisplayName $p.N -Direction Inbound -Action Allow `
                -Protocol TCP -LocalPort $p.P -Profile Any | Out-Null
            Write-Ok "已放行 $($p.P)"
        }
        else { Write-Ok "已存在规则 $($p.N)" }
    }
}
else { Write-Warn2 "非管理员, 跳过防火墙配置" }

# ---------- 3.1 MySQL 注册为开机自启服务 ----------
Write-Step "[5/8] 注册 MySQL 系统服务 (绿色版重启后不会自动运行)"
$mysqldExe = Join-Path $MySqlHome "bin\mysqld.exe"
$mysqldIni = Join-Path $MySqlHome "my.ini"
if (-not (Test-Path $mysqldExe)) {
    Write-Warn2 "未找到 $mysqldExe, 跳过服务注册"
}
elseif (-not $isAdmin) {
    Write-Warn2 "非管理员, 跳过 MySQL 服务注册 (重启后 MySQL 不会自动启动)"
}
else {
    $svc = Get-Service -Name "MySQL" -ErrorAction SilentlyContinue
    if ($svc) {
        Write-Ok "服务已存在: MySQL ($($svc.Status))"
    }
    else {
        & $mysqldExe --install MySQL --defaults-file="$mysqldIni" | Out-Null
        if ($LASTEXITCODE -eq 0) {
            Set-Service -Name "MySQL" -StartupType Automatic
            Write-Ok "已注册服务 MySQL (自动启动), 下次开机生效"
        }
        else { Write-Warn2 "服务注册失败, 请手动执行: $mysqldExe --install MySQL --defaults-file=`"$mysqldIni`"" }
    }
}
# 当前若已有手工启动的 mysqld 进程, 数据库照常可用, 不必强行切换
if (Get-Process mysqld -ErrorAction SilentlyContinue) { Write-Ok "MySQL 进程运行中 (3306 可用)" }

# ---------- 4. 数据库连通性 ----------
Write-Step "[6/8] 检查 MySQL 是否允许局域网访问"
$dbOk = Test-NetConnection -ComputerName $ServerIp -Port 3306 -InformationLevel Quiet -WarningAction SilentlyContinue
if ($dbOk) { Write-Ok "本机 $ServerIp`:3306 可连通" }
else {
    Write-Warn2 "本机 3306 端口未监听在局域网地址上, Ubuntu 那套将连不上数据库"
    Write-Host "        请确认 my.ini 中 bind-address = 0.0.0.0 (或注释掉该行) 后重启 MySQL 服务" -ForegroundColor DarkYellow
}
# 用 .env 里的专用账号真实登录一次, 确认远程账号与库权限都已就绪
$connStr = (Select-String -Path ".env" -Pattern '^DB_CONNECTION_STRING=').Line -replace '^DB_CONNECTION_STRING=','' -replace '"',''
$dbUser = ([regex]'User ID=([^;]+)').Match($connStr).Groups[1].Value
$dbPwd  = ([regex]'Password=([^;]+)').Match($connStr).Groups[1].Value
$dbName = ([regex]'Database=([^;]+)').Match($connStr).Groups[1].Value
$mysqlClient = Join-Path $MySqlHome "bin\mysql.exe"
if ((Test-Path $mysqlClient) -and $dbUser) {
    $out = & $mysqlClient "--host=$ServerIp" "--port=3306" "-u$dbUser" "-p$dbPwd" -N -e "select count(*) from $dbName.customerinfo;" 2>&1
    if ($LASTEXITCODE -eq 0) { Write-Ok "账号 $dbUser 已可通过 $ServerIp 登录 $dbName 库" }
    else { Write-Warn2 "账号 $dbUser 登录失败, 请检查远程账号与权限" }
}

# ---------- 5. 构建镜像 ----------
Write-Step "[7/8] 构建镜像"
$apiExists = (docker image inspect sale-api:1.0 2>$null) -and ($LASTEXITCODE -eq 0)
$webExists = (docker image inspect sale-web:1.0 2>$null) -and ($LASTEXITCODE -eq 0)

if ($Rebuild -or -not $apiExists) {
    Write-Host "    构建后端镜像 sale-api:1.0 ..." -ForegroundColor DarkYellow
    docker build -t sale-api:1.0 $ApiProject
    if ($LASTEXITCODE -ne 0) { throw "后端镜像构建失败" }
    Write-Ok "sale-api:1.0"
}
else { Write-Ok "已存在 sale-api:1.0 (需要更新代码请加 -Rebuild)" }

if ($Rebuild -or -not $webExists) {
    Write-Host "    构建前端镜像 sale-web:1.0 (整仓构建, 首次较慢)..." -ForegroundColor DarkYellow
    docker build -t sale-web:1.0 $FrontendRoot
    if ($LASTEXITCODE -ne 0) { throw "前端镜像构建失败" }
    Write-Ok "sale-web:1.0"
}
else { Write-Ok "已存在 sale-web:1.0 (需要更新代码请加 -Rebuild)" }

# PDF 导出依赖 gotenberg, 确保镜像存在 (Ubuntu 侧会从镜像包中导入)
$gotenbergExists = (docker image inspect gotenberg/gotenberg:8 2>$null) -and ($LASTEXITCODE -eq 0)
if (-not $gotenbergExists) {
    Write-Host "    拉取 gotenberg/gotenberg:8 (PDF 导出依赖)..." -ForegroundColor DarkYellow
    docker pull gotenberg/gotenberg:8
    if ($LASTEXITCODE -ne 0) { throw "gotenberg 镜像拉取失败" }
    Write-Ok "gotenberg/gotenberg:8"
}
else { Write-Ok "已存在 gotenberg/gotenberg:8" }

# ---------- 6. 启动 ----------
Write-Step "[8/8] 启动容器"
docker compose up -d
if ($LASTEXITCODE -ne 0) { throw "docker compose 启动失败" }

Start-Sleep -Seconds 6
docker compose ps
Write-Ok "容器已启动"

# ---------- 7. 导出镜像给 Ubuntu 用 ----------
Write-Host "`n    正在导出镜像 (供 Ubuntu 虚拟机导入, 无需在虚拟机内联网构建)..." -ForegroundColor DarkYellow
docker save -o $ImageTar sale-api:1.0 sale-web:1.0 gotenberg/gotenberg:8
if ($LASTEXITCODE -eq 0) {
    $sizeMB = [math]::Round((Get-Item $ImageTar).Length / 1MB, 1)
    Write-Ok "镜像包: $ImageTar ($sizeMB MB)"
}
else { Write-Warn2 "镜像导出失败, 可在 Ubuntu 上用 git 源码自行构建" }

Write-Host ""
Write-Host "==============================================" -ForegroundColor Green
Write-Host " Windows 部署完成" -ForegroundColor Green
Write-Host "----------------------------------------------" -ForegroundColor Green
Write-Host " 访问地址: http://$ServerIp`:$WebPort" -ForegroundColor White
Write-Host " 接口文档: http://$ServerIp`:$WebPort/doc" -ForegroundColor White
Write-Host " 查看日志: docker logs -f sale-api" -ForegroundColor White
Write-Host " 重启服务: docker compose restart" -ForegroundColor White
Write-Host "----------------------------------------------" -ForegroundColor Green
Write-Host " 下一步: 把下面两样东西复制到 Ubuntu 虚拟机" -ForegroundColor Green
Write-Host "   1) $ImageTar" -ForegroundColor White
Write-Host "   2) deploy 目录 (.env.ubuntu / docker-compose.yml / deploy-ubuntu.sh)" -ForegroundColor White
Write-Host "==============================================" -ForegroundColor Green