$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Get-Sha256([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Resolve-SafePath([string]$RelativePath, [string]$Root) {
    if ([string]::IsNullOrWhiteSpace($RelativePath)) {
        throw "مسیر خالی در فایل به‌روزرسانی وجود دارد."
    }

    $normalized = $RelativePath.Replace('/', '\')
    if ([IO.Path]::IsPathRooted($normalized) -or $normalized -match '(^|\\)\.\.(\\|$)') {
        throw "مسیر غیرمجاز در بسته به‌روزرسانی: $RelativePath"
    }

    $rootFull = [IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
    $fullPath = [IO.Path]::GetFullPath((Join-Path $Root $normalized))
    if (-not $fullPath.StartsWith($rootFull, [StringComparison]::OrdinalIgnoreCase)) {
        throw "مسیر فایل از پوشه برنامه خارج می‌شود: $RelativePath"
    }

    return $fullPath
}

$installRoot = [IO.Path]::GetFullPath($PSScriptRoot)
$manifestPath = Join-Path $installRoot 'mini-update-manifest.json'
$payloadRoot = Join-Path $installRoot 'payload'
$exePath = Join-Path $installRoot 'MAAL.exe'

try {
    Write-Host ""
    Write-Host "MAAL Mini Updater" -ForegroundColor Cyan
    Write-Host "-----------------" -ForegroundColor Cyan

    if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) {
        throw "فایل MAAL.exe پیدا نشد. محتویات ZIP را مستقیماً در پوشه‌ای استخراج کنید که فایل MAAL.exe داخل آن است."
    }
    if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
        throw "mini-update-manifest.json پیدا نشد. بسته کامل Mini Update را در پوشه برنامه استخراج کنید."
    }
    if (-not (Test-Path -LiteralPath $payloadRoot -PathType Container)) {
        throw "پوشه payload پیدا نشد. استخراج بسته ناقص است."
    }

    $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($manifest.product -ne 'MAAL' -or [int]$manifest.schemaVersion -ne 1) {
        throw "ساختار یا محصول این بسته به‌روزرسانی معتبر نیست."
    }
    if ([string]::IsNullOrWhiteSpace([string]$manifest.targetVersion)) {
        throw "شماره نسخه مقصد در manifest مشخص نشده است."
    }

    $versionPath = Join-Path $installRoot 'version.json'
    if (Test-Path -LiteralPath $versionPath -PathType Leaf) {
        $installedInfo = Get-Content -LiteralPath $versionPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ([string]$installedInfo.version -ne [string]$manifest.baseVersion) {
            throw "نسخه نصب‌شده ($($installedInfo.version)) با نسخه مبنای این بسته ($($manifest.baseVersion)) یکسان نیست. برای جلوگیری از خرابی، آپدیت انجام نشد."
        }
    }
    else {
        Write-Host "نسخه نصب‌شده قدیمی است؛ سازگاری فایل‌های پایه با هش بررسی می‌شود." -ForegroundColor Yellow
    }

    if (-not [string]::IsNullOrWhiteSpace([string]$manifest.baseExeSha256)) {
        if ((Get-Sha256 $exePath) -ne ([string]$manifest.baseExeSha256).ToLowerInvariant()) {
            throw "این بسته برای فایل اجرایی نسخه دیگری ساخته شده است. نسخه کامل MAAL را نصب کنید."
        }
    }

    $files = @($manifest.files)
    $deleteFiles = @($manifest.deleteFiles)

    if (($files.Count + $deleteFiles.Count) -eq 0) {
        throw "این بسته هیچ تغییری برای اعمال ندارد."
    }

    # Validate every payload and every base file before changing anything.
    foreach ($entry in $files) {
        $targetPath = Resolve-SafePath ([string]$entry.path) $installRoot
        $payloadPath = Resolve-SafePath ([string]$entry.path) $payloadRoot

        if (-not (Test-Path -LiteralPath $payloadPath -PathType Leaf)) {
            throw "فایل payload ناقص است: $($entry.path)"
        }
        if ((Get-Sha256 $payloadPath) -ne ([string]$entry.sha256).ToLowerInvariant()) {
            throw "هش فایل دانلودشده صحیح نیست: $($entry.path)"
        }

        if ($null -ne $entry.baseSha256 -and -not [string]::IsNullOrWhiteSpace([string]$entry.baseSha256)) {
            if (-not (Test-Path -LiteralPath $targetPath -PathType Leaf)) {
                throw "فایل پایه موردنیاز پیدا نشد: $($entry.path)"
            }
            if ((Get-Sha256 $targetPath) -ne ([string]$entry.baseSha256).ToLowerInvariant()) {
                throw "فایل $($entry.path) با نسخه پایه مطابقت ندارد. احتمالاً نسخه دیگری نصب است؛ آپدیت متوقف شد."
            }
        }
        elseif (Test-Path -LiteralPath $targetPath) {
            throw "فایل جدید $($entry.path) از قبل وجود دارد؛ نسخه نصب‌شده با این بسته سازگار نیست."
        }
    }

    foreach ($entry in $deleteFiles) {
        $targetPath = Resolve-SafePath ([string]$entry.path) $installRoot
        if (-not (Test-Path -LiteralPath $targetPath -PathType Leaf)) {
            throw "فایل موردنیاز برای حذف پیدا نشد: $($entry.path)"
        }
        if ((Get-Sha256 $targetPath) -ne ([string]$entry.baseSha256).ToLowerInvariant()) {
            throw "فایل $($entry.path) با نسخه پایه مطابقت ندارد؛ حذف انجام نشد."
        }
    }

    # Close only MAAL instances that point to this installation folder.
    $running = @(Get-Process -Name 'MAAL' -ErrorAction SilentlyContinue | Where-Object {
        try {
            -not [string]::IsNullOrWhiteSpace($_.Path) -and
            [IO.Path]::GetFullPath($_.Path).Equals($exePath, [StringComparison]::OrdinalIgnoreCase)
        }
        catch { $false }
    })

    foreach ($process in $running) {
        Write-Host "درخواست بستن برنامه MAAL..." -ForegroundColor Yellow
        [void]$process.CloseMainWindow()
        if (-not $process.WaitForExit(30000)) {
            throw "برنامه MAAL هنوز باز است. آن را ببندید و دوباره Apply-MAAL-MiniUpdate.cmd را اجرا کنید."
        }
    }

    $backupParent = Join-Path $env:LOCALAPPDATA 'MAAL\UpdateBackups'
    $stamp = (Get-Date).ToString('yyyyMMdd-HHmmss')
    $backupRoot = Join-Path $backupParent ("{0}-{1}" -f $manifest.targetVersion, $stamp)
    New-Item -ItemType Directory -Force -Path $backupRoot | Out-Null

    $rollback = New-Object System.Collections.ArrayList

    # Back up all files that will be replaced or removed.
    foreach ($entry in $files) {
        $relative = [string]$entry.path
        $targetPath = Resolve-SafePath $relative $installRoot
        $existed = Test-Path -LiteralPath $targetPath -PathType Leaf
        $backupPath = $null

        if ($existed) {
            $backupPath = Resolve-SafePath $relative $backupRoot
            $backupDirectory = Split-Path -Parent $backupPath
            New-Item -ItemType Directory -Force -Path $backupDirectory | Out-Null
            Copy-Item -LiteralPath $targetPath -Destination $backupPath -Force
        }

        [void]$rollback.Add([pscustomobject]@{
            path = $relative
            existed = $existed
            backupPath = $backupPath
        })
    }

    foreach ($entry in $deleteFiles) {
        $relative = [string]$entry.path
        $targetPath = Resolve-SafePath $relative $installRoot
        $backupPath = Resolve-SafePath $relative $backupRoot
        $backupDirectory = Split-Path -Parent $backupPath
        New-Item -ItemType Directory -Force -Path $backupDirectory | Out-Null
        Copy-Item -LiteralPath $targetPath -Destination $backupPath -Force

        [void]$rollback.Add([pscustomobject]@{
            path = $relative
            existed = $true
            backupPath = $backupPath
        })
    }

    try {
        foreach ($entry in $files) {
            $targetPath = Resolve-SafePath ([string]$entry.path) $installRoot
            $payloadPath = Resolve-SafePath ([string]$entry.path) $payloadRoot
            $targetDirectory = Split-Path -Parent $targetPath
            New-Item -ItemType Directory -Force -Path $targetDirectory | Out-Null
            Copy-Item -LiteralPath $payloadPath -Destination $targetPath -Force

            if ((Get-Sha256 $targetPath) -ne ([string]$entry.sha256).ToLowerInvariant()) {
                throw "اعتبارسنجی فایل پس از کپی ناموفق بود: $($entry.path)"
            }
        }

        foreach ($entry in $deleteFiles) {
            $targetPath = Resolve-SafePath ([string]$entry.path) $installRoot
            Remove-Item -LiteralPath $targetPath -Force
        }
    }
    catch {
        Write-Host "خطا هنگام اعمال آپدیت؛ بازگردانی فایل‌های قبلی..." -ForegroundColor Red
        for ($i = $rollback.Count - 1; $i -ge 0; $i--) {
            $state = $rollback[$i]
            $targetPath = Resolve-SafePath ([string]$state.path) $installRoot

            if ($state.existed -and $state.backupPath -and (Test-Path -LiteralPath $state.backupPath -PathType Leaf)) {
                $targetDirectory = Split-Path -Parent $targetPath
                New-Item -ItemType Directory -Force -Path $targetDirectory | Out-Null
                Copy-Item -LiteralPath $state.backupPath -Destination $targetPath -Force
            }
            elseif (-not $state.existed -and (Test-Path -LiteralPath $targetPath -PathType Leaf)) {
                Remove-Item -LiteralPath $targetPath -Force
            }
        }
        throw
    }

    Write-Host ""
    Write-Host "به‌روزرسانی MAAL با موفقیت انجام شد." -ForegroundColor Green
    Write-Host "نسخه جدید: $($manifest.targetVersion)" -ForegroundColor Green
    Write-Host "نسخه قبلی برای بازگشت در این مسیر نگهداری شد:"
    Write-Host $backupRoot -ForegroundColor Gray

    Remove-Item -LiteralPath $payloadRoot -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $manifestPath -Force -ErrorAction SilentlyContinue
    exit 0
}
catch {
    Write-Host ""
    Write-Host "به‌روزرسانی انجام نشد:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host "هیچ فایل دیتابیس یا اطلاعات فروشگاهی توسط این ابزار تغییر داده نمی‌شود." -ForegroundColor Yellow
    exit 1
}
