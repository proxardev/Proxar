param(
    [string[]]$NuGetPackages,
    [switch]$WhatIf
)

# ========== 配置区：指定要清理的 NuGet 包 ==========
if (-not $NuGetPackages -or $NuGetPackages.Count -eq 0) {
    $Packages = @(
        "Proxar.ServiceCore",
        "Proxar.Abstractions",
        "Proxar.Core"
        # 加更多，支持通配符如 "Proxar.*"
    )
} else {
    $Packages = $NuGetPackages
}
# ===================================================

# 工程根目录 = 脚本所在目录（也就是当前工程）
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  工程清理工具" -ForegroundColor Cyan
Write-Host "  工程目录: $RootDir" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

if ($WhatIf) {
    Write-Host "[预览模式] 不会真正删除`n" -ForegroundColor Yellow
}

# ---------- 第 1 步：清理构建产物 ----------
Write-Host "`n[1/2] 清理构建产物 (bin, obj, out, .vs ...)" -ForegroundColor Green

$DirsToClean = @("bin", "obj", "out", "artifacts", ".vs")
$FilePatterns = @("*.csproj.user", "*.suo", "project.assets.json", "*.userprefs")

foreach ($dir in $DirsToClean) {
    $targets = Get-ChildItem -Path $RootDir -Directory -Filter $dir -Recurse -Force -ErrorAction SilentlyContinue
    foreach ($t in $targets) {
        if ($WhatIf) {
            Write-Host "  [预览] 将删除: $($t.FullName)"
        } else {
            Write-Host "  删除: $($t.FullName)"
            Remove-Item -Path $t.FullName -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

foreach ($pattern in $FilePatterns) {
    $files = Get-ChildItem -Path $RootDir -File -Filter $pattern -Recurse -Force -ErrorAction SilentlyContinue
    foreach ($f in $files) {
        if ($WhatIf) {
            Write-Host "  [预览] 将删除: $($f.FullName)"
        } else {
            Write-Host "  删除: $($f.FullName)"
            Remove-Item -Path $f.FullName -Force -ErrorAction SilentlyContinue
        }
    }
}

# ---------- 第 2 步：清理 NuGet 缓存 ----------
Write-Host "`n[2/2] 清理 NuGet 缓存" -ForegroundColor Green

# 探测缓存目录
$CacheDirs = @()
if ($env:NUGET_PACKAGES) { $CacheDirs += $env:NUGET_PACKAGES }
$CacheDirs += "$env:USERPROFILE\.nuget\packages"
$CacheDirs += "$env:LOCALAPPDATA\NuGet\v3-cache"

$NuGetCacheRoot = $null
foreach ($d in $CacheDirs) {
    if ($d -and (Test-Path $d)) { $NuGetCacheRoot = $d; break }
}

if (-not $NuGetCacheRoot) {
    Write-Host "  未找到 NuGet 缓存目录，跳过。" -ForegroundColor Yellow
} else {
    Write-Host "  缓存目录: $NuGetCacheRoot"
    foreach ($pkg in $Packages) {
        $resolved = Get-ChildItem -Path $NuGetCacheRoot -Directory -Filter $pkg -ErrorAction SilentlyContinue
        if ($resolved.Count -eq 0) {
            Write-Host "  未找到: $pkg" -ForegroundColor Gray
            continue
        }
        foreach ($r in $resolved) {
            if ($WhatIf) {
                Write-Host "  [预览] 将删除包: $($r.FullName)"
            } else {
                Write-Host "  删除包: $($r.FullName)"
                Remove-Item -Path $r.FullName -Recurse -Force -ErrorAction SilentlyContinue
            }
        }
    }
}

Write-Host "`n========================================" -ForegroundColor Cyan
if ($WhatIf) {
    Write-Host "  预览完成。去掉 --whatif 执行清理。" -ForegroundColor Yellow
} else {
    Write-Host "  清理完成！" -ForegroundColor Green
}
Write-Host "========================================" -ForegroundColor Cyan