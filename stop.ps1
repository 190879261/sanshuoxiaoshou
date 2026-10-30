# ============================================================
#  一键停止 - 三硕销售平台（结束监听 6600 / 6601 的进程）
# ============================================================
Write-Host '=== 三硕销售平台 一键停止 ===' -ForegroundColor Cyan

foreach ($port in 6600, 6601) {
    $pids = @()
    foreach ($line in (netstat -ano)) {
        if ($line -match ":$port\s.*LISTENING") {
            $procId = ($line -split '\s+')[-1]
            if ($procId -match '^\d+$') { $pids += [int]$procId }
        }
    }
    $pids = $pids | Sort-Object -Unique

    if ($pids.Count -eq 0) {
        Write-Host "[端口 $port] 无监听进程"
    } else {
        foreach ($procId in $pids) {
            try {
                Stop-Process -Id $procId -Force -ErrorAction Stop
                Write-Host "[端口 $port] 已停止进程 PID $procId" -ForegroundColor Green
            } catch {
                Write-Host "[端口 $port] 停止 PID $procId 失败：$($_.Exception.Message)" -ForegroundColor Yellow
            }
        }
    }
}

Write-Host '完成。'
