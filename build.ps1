# ============================================================================
# build.ps1 - S44 Pak Compressor build script (single-file exe)
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
#   powershell ... -File ...\build.ps1 -Ui        (WinForms UI, later stage)
#   powershell ... -File ...\build.ps1 -Out path  (custom output name)
#
# Pipeline matches installer v5.0: csc-compiled stub + appended CNPDATA2 blob.
# ============================================================================
param(
    [switch]$Ui,
    [string]$Out
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$W      = $PSScriptRoot
$CSC    = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$SRC    = Join-Path $W 'src'
$TOOLS  = Join-Path $W 'tools\unrealpak'
$BUILD  = Join-Path $W 'build'

function Step($msg) { Write-Host ''; Write-Host "=== $msg ===" -ForegroundColor Cyan }

function DeflateBytes([byte[]]$data) {
    $ms = New-Object IO.MemoryStream
    $ds = New-Object IO.Compression.DeflateStream($ms, [IO.Compression.CompressionMode]::Compress)
    try { $ds.Write($data, 0, $data.Length) } finally { $ds.Dispose() }
    # leading comma prevents PowerShell from unrolling the array
    return ,([byte[]]$ms.ToArray())
}

if (-not (Test-Path -LiteralPath $CSC)) { throw "csc not found: $CSC" }
if (-not (Test-Path -LiteralPath $BUILD)) { New-Item -ItemType Directory -Path $BUILD | Out-Null }

if (-not $Out) {
    if ($Ui) { $Out = Join-Path $BUILD 'S44_PakCompressor_v1.0.0.exe' }
    else     { $Out = Join-Path $BUILD 'S44_PakCompressor_cli.exe' }
}

# ---------- 1. compile ----------
Step '1. compile stub'
$target = if ($Ui) { 'winexe' } else { 'exe' }
$refs = @(
    'System.dll', 'System.Core.dll', 'System.Windows.Forms.dll',
    'System.Drawing.dll', 'System.Data.dll', 'System.Xml.dll'
) | ForEach-Object { "/r:$_" }
$compilerDir = Split-Path -Parent $CSC
$refs += "/r:$(Join-Path $compilerDir 'System.IO.Compression.dll')"

$sources = @(Get-ChildItem -LiteralPath $SRC -Filter '*.cs' -File | Select-Object -ExpandProperty FullName)
if ($sources.Count -eq 0) { throw "no .cs files under $SRC" }

$defines = @()
if ($Ui) { $defines += '/define:UI' }

& $CSC /nologo /optimize+ "/target:$target" `
    "/out:$Out" `
    "/win32icon:$(Join-Path $SRC 'app.ico')" `
    "/win32manifest:$(Join-Path $SRC 'app.manifest')" `
    $defines $refs $sources

if ($LASTEXITCODE -ne 0) { throw "compile failed, exit=$LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $Out)) { throw 'stub not produced' }
Write-Host ("  stub: {0:N0} B" -f (Get-Item -LiteralPath $Out).Length) -ForegroundColor Green

# ---------- 2. resource list ----------
Step '2. resource list'
$names = @(
    'UnrealPak.exe', 'UnrealPak.version', 'UnrealPak.modules',
    'UnrealPak-Core.dll', 'UnrealPak-CoreUObject.dll', 'UnrealPak-PakFile.dll',
    'UnrealPak-PakFileUtilities.dll', 'UnrealPak-DerivedDataCache.dll',
    'UnrealPak-RSA.dll', 'UnrealPak-SSL.dll', 'UnrealPak-Projects.dll',
    'UnrealPak-Analytics.dll', 'UnrealPak-BuildSettings.dll',
    'UnrealPak-Json.dll', 'UnrealPak-TraceLog.dll', 'ddc_engine.ini'
)
$resources = @()
foreach ($n in $names) {
    $p = Join-Path $TOOLS $n
    if (-not (Test-Path -LiteralPath $p)) { throw "missing resource: $p" }
    $resources += [pscustomobject]@{ Name = $n; Path = $p }
}

$i18nDir = Join-Path $W 'i18n'
if (Test-Path -LiteralPath $i18nDir) {
    foreach ($f in Get-ChildItem -LiteralPath $i18nDir -Filter '*.txt' -File) {
        $resources += [pscustomobject]@{ Name = ('i18n/' + $f.Name); Path = $f.FullName }
    }
}
$rawTotal = ($resources | ForEach-Object { (Get-Item -LiteralPath $_.Path).Length } | Measure-Object -Sum).Sum
Write-Host ("  {0} resources, {1:N0} B raw" -f $resources.Count, $rawTotal)

# ---------- 3. append ----------
Step '3. append CNPDATA2'
$stubSize = (Get-Item -LiteralPath $Out).Length
$fs = [IO.File]::Open($Out, [IO.FileMode]::Append, [IO.FileAccess]::Write, [IO.FileShare]::Read)
$bw = New-Object IO.BinaryWriter($fs)
$expected = $stubSize + 8 + 4
$saved = 0
try {
    $bw.Write([Text.Encoding]::ASCII.GetBytes('CNPDATA2'))
    $bw.Write([uint32]$resources.Count)
    foreach ($r in $resources) {
        [byte[]]$nb  = [Text.Encoding]::UTF8.GetBytes($r.Name)
        [byte[]]$raw = [IO.File]::ReadAllBytes($r.Path)
        [byte[]]$store = $raw
        if ($raw.Length -le 52428800) {
            [byte[]]$z = DeflateBytes $raw
            if ($z.Length -lt ($raw.Length * 0.85)) { $store = $z }
        }
        $saved += ($raw.Length - $store.Length)
        $bw.Write([uint32]$nb.Length)
        $bw.Write([byte[]]$nb)
        $bw.Write([int64]$store.Length)
        $bw.Write([int64]$raw.Length)
        $bw.Write([byte[]]$store)
        $expected += 4 + $nb.Length + 8 + 8 + $store.Length
    }
    $bw.Flush()
} finally {
    $bw.Dispose(); $fs.Dispose()
}

$actual = (Get-Item -LiteralPath $Out).Length
Write-Host ("  expected {0:N0} B, actual {1:N0} B, saved {2:N0} B" -f $expected, $actual, $saved)
if ($actual -ne $expected) { throw "output length mismatch (stub+blob assembly broken)" }

# ---------- 4. verify ----------
Step '4. verify'
$bytes = [IO.File]::ReadAllBytes($Out)
$magic = [Text.Encoding]::ASCII.GetBytes('CNPDATA2')
$pos = -1
for ($i = $bytes.Length - $magic.Length; $i -ge 0; $i--) {
    $ok = $true
    for ($j = 0; $j -lt $magic.Length; $j++) { if ($bytes[$i + $j] -ne $magic[$j]) { $ok = $false; break } }
    if ($ok) { $pos = $i; break }
}
if ($pos -lt 0) { throw 'CNPDATA2 magic not found' }
$cnt = [BitConverter]::ToInt32($bytes, $pos + 8)
Write-Host ("  magic at {0:N0}, count={1}" -f $pos, $cnt) -ForegroundColor Green
if ($cnt -ne $resources.Count) { throw "resource count mismatch: $cnt" }

$sha = (Get-FileHash -LiteralPath $Out -Algorithm SHA256).Hash
$size = (Get-Item -LiteralPath $Out).Length
Write-Host ''
Write-Host ("DONE  {0}" -f $Out) -ForegroundColor Green
Write-Host ("  size   {0:N0} B ({1:F1} MB)" -f $size, ($size / 1MB))
Write-Host ("  sha256 {0}" -f $sha)
