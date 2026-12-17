param(
    [string]$CursorDir = "",
    [string]$Output = "dist\NaiwaCursorManager.exe"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework 4 编译器: $csc"
}

$outPath = if ([System.IO.Path]::IsPathRooted($Output)) { $Output } else { Join-Path $root $Output }
$outDir = Split-Path -Parent $outPath
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/utf8output",
    "/out:$outPath",
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll"
)

$tempIco = $null
if (-not [string]::IsNullOrWhiteSpace($CursorDir)) {
    $resolvedCursorDir = if ([System.IO.Path]::IsPathRooted($CursorDir)) { $CursorDir } else { Join-Path $root $CursorDir }
    if (-not (Test-Path $resolvedCursorDir)) {
        throw "未找到光标素材目录: $resolvedCursorDir"
    }

    $curFiles = Get-ChildItem -Path $resolvedCursorDir -Filter "*.cur"
    if ($curFiles.Count -lt 17) {
        throw "素材目录中 .cur 文件不足 17 个，当前找到 $($curFiles.Count) 个。"
    }

    foreach ($file in $curFiles) {
        $argsList += "/resource:$($file.FullName),$($file.Name)"
    }

    $normalCur = Join-Path $resolvedCursorDir "normal_select.cur"
    if (Test-Path $normalCur) {
        $tempIco = Join-Path $outDir "app_temp.ico"
        $bytes = [System.IO.File]::ReadAllBytes($normalCur)
        $bytes[2] = 1
        $bytes[3] = 0
        $count = [BitConverter]::ToUInt16($bytes, 4)
        for ($i = 0; $i -lt $count; $i++) {
            $off = 6 + 16 * $i
            $bytes[$off + 4] = 1
            $bytes[$off + 5] = 0
            $bytes[$off + 6] = 32
            $bytes[$off + 7] = 0
        }
        [System.IO.File]::WriteAllBytes($tempIco, $bytes)
        $argsList += "/win32icon:$tempIco"
    }
}

$sources = @(
    (Join-Path $root "src\CursorService.cs"),
    (Join-Path $root "src\RoundedControls.cs"),
    (Join-Path $root "src\SmoothSnapSlider.cs"),
    (Join-Path $root "src\MainForm.cs"),
    (Join-Path $root "src\Program.cs")
)
$argsList += $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

if ($tempIco -and (Test-Path $tempIco)) {
    Remove-Item -Force $tempIco
}

Write-Host "Build succeeded: $outPath"
