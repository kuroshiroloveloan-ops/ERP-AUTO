param(
    [switch]$Test,
    [switch]$BuildApp = $true
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc64 = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$csc32 = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
$csc   = if (Test-Path $csc64) { $csc64 } elseif (Test-Path $csc32) { $csc32 } else { throw "Không tìm thấy trình biên dịch .NET Framework 4.x csc.exe trên Windows!" }
$bin  = Join-Path $root "bin"
New-Item -ItemType Directory -Force -Path $bin | Out-Null

$refs = @(
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Xml.dll",
    "/r:System.Xml.Linq.dll",
    "/r:System.IO.Compression.dll",
    "/r:System.IO.Compression.FileSystem.dll",
    "/r:System.Web.Extensions.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll"
)

$srcFiles = @(Get-ChildItem (Join-Path $root "src") -Recurse -Filter "*.cs" -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
$icoFile  = Join-Path $root "assets\app.ico"
$iconArgs = @()
if (Test-Path $icoFile) {
    $iconArgs = @(
        "/win32icon:$icoFile",
        "/resource:$icoFile,VonmaxErp.app.ico"
    )
}

if ($Test) {
    $srcNoMain = @($srcFiles | Where-Object { $_ -notmatch '\\Program\.cs$' })
    $testFiles = @(Get-ChildItem (Join-Path $root "tests") -Recurse -Filter "*.cs" | ForEach-Object { $_.FullName })
    $allTestSrc = $srcNoMain + $testFiles
    $testExe = Join-Path $bin "VonmaxErpTests.exe"
    & $csc /nologo /utf8output /target:exe "/out:$testExe" @refs @iconArgs @allTestSrc
    if ($LASTEXITCODE -ne 0) {
        throw "Test compilation failed with exit code $LASTEXITCODE"
    }
    & $testExe
    if ($LASTEXITCODE -ne 0) {
        throw "Test suite failed with exit code $LASTEXITCODE"
    }
}

if ($BuildApp -and -not $Test) {
    $appExe = Join-Path $bin "VonmaxErpAutomator.exe"
    & $csc /nologo /utf8output /target:winexe "/out:$appExe" @refs @iconArgs @srcFiles
    if ($LASTEXITCODE -ne 0) {
        throw "App compilation failed with exit code $LASTEXITCODE"
    }
    Write-Host "Built successfully: $appExe"
}
