param(
    [switch]$Test,
    [switch]$BuildApp = $true,
    [switch]$Release,
    [string]$Version = ""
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

$srcFiles     = @(Get-ChildItem (Join-Path $root "src") -Recurse -Filter "*.cs" -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
$icoFile      = Join-Path $root "assets\app.ico"
$manifestFile = Join-Path $root "assets\app.manifest"
$rulesFile    = Join-Path $root "rules\default_rules.json"

$embedArgs = @()
if (Test-Path $icoFile) {
    $embedArgs += "/win32icon:$icoFile"
    $embedArgs += "/resource:$icoFile,DigiFlowErp.app.ico"
}
if (Test-Path $manifestFile) {
    $embedArgs += "/win32manifest:$manifestFile"
}
if (Test-Path $rulesFile) {
    $embedArgs += "/resource:$rulesFile,DigiFlowErp.default_rules.json"
}

$tempVerFile = $null
$verCompilerArgs = @()
if (-not [string]::IsNullOrWhiteSpace($Version)) {
    $cleanVer = $Version.Trim().TrimStart('v', 'V')
    $parts = $cleanVer.Split('.')
    while ($parts.Count -lt 4) { $parts += "0" }
    $fourPartVer = ($parts[0..3] -join ".")
    $tempVerFile = Join-Path $env:TEMP ("DigiFlowBuildVer_" + [Guid]::NewGuid().ToString("N") + ".cs")
    $verCode = "using System.Reflection;`r`n[assembly: AssemblyVersion(`"$fourPartVer`")]`r`n[assembly: AssemblyFileVersion(`"$fourPartVer`")]`r`n"
    [System.IO.File]::WriteAllText($tempVerFile, $verCode, [System.Text.Encoding]::UTF8)
    $verCompilerArgs += "/define:CUSTOM_BUILD_VERSION"
    Write-Host "Stamping build version: $fourPartVer"
}

try {
    if ($Test) {
        $srcNoMain = @($srcFiles | Where-Object { $_ -notmatch '\\Program\.cs$' })
        $testFiles = @(Get-ChildItem (Join-Path $root "tests") -Recurse -Filter "*.cs" | ForEach-Object { $_.FullName })
        $allTestSrc = $srcNoMain + $testFiles
        if ($tempVerFile) { $allTestSrc += $tempVerFile }
        $testExe = Join-Path $bin "DigiFlowErpTests.exe"
        & $csc /nologo /utf8output /target:exe "/out:$testExe" @refs @embedArgs @verCompilerArgs @allTestSrc
        if ($LASTEXITCODE -ne 0) {
            throw "Test compilation failed with exit code $LASTEXITCODE"
        }
        & $testExe
        if ($LASTEXITCODE -ne 0) {
            throw "Test suite failed with exit code $LASTEXITCODE"
        }
    }

    if (($BuildApp -and -not $Test) -or $Release) {
        $appExe = Join-Path $bin "DigiFlowErpAutomator.exe"
        $appBuildSrc = $srcFiles
        if ($tempVerFile) { $appBuildSrc = $srcFiles + @($tempVerFile) }
        & $csc /nologo /utf8output /optimize+ /target:winexe "/out:$appExe" @refs @embedArgs @verCompilerArgs @appBuildSrc
        if ($LASTEXITCODE -ne 0) {
            throw "App compilation failed with exit code $LASTEXITCODE"
        }
        Write-Host "Built standalone single-file app: $appExe"
    }

    if ($Release) {
        $dist = Join-Path $root "dist"
        New-Item -ItemType Directory -Force -Path $dist | Out-Null

        $appExe = Join-Path $bin "DigiFlowErpAutomator.exe"
        $portableExe = Join-Path $dist "DigiFlowErpAutomator-Portable.exe"
        Copy-Item -Path $appExe -Destination $portableExe -Force
        Write-Host "Built single-file Portable EXE: $portableExe ($((Get-Item $portableExe).Length) bytes)"

        $setupExe = Join-Path $dist "DigiFlowErpAutomator-Setup.exe"
        $setupSrc = @(
            (Join-Path $root "installer\SetupProgram.cs"),
            (Join-Path $root "src\Core\SetupInstaller.cs")
        )
        if ($tempVerFile) { $setupSrc += $tempVerFile }
        $setupArgs = @(
            "/r:System.dll",
            "/r:System.Core.dll",
            "/r:System.Drawing.dll",
            "/r:System.Windows.Forms.dll",
            "/resource:$appExe,DigiFlowSetup.Payload.exe"
        )
        if (Test-Path $icoFile) {
            $setupArgs += "/win32icon:$icoFile"
            $setupArgs += "/resource:$icoFile,DigiFlowSetup.app.ico"
        }
        if (Test-Path $manifestFile) {
            $setupArgs += "/win32manifest:$manifestFile"
        }

        & $csc /nologo /utf8output /optimize+ /target:winexe "/out:$setupExe" @setupArgs @verCompilerArgs @setupSrc
        if ($LASTEXITCODE -ne 0) {
            throw "Setup installer compilation failed with exit code $LASTEXITCODE"
        }
        Write-Host "Built single-file Setup Installer EXE: $setupExe ($((Get-Item $setupExe).Length) bytes)"
    }
} finally {
    if ($tempVerFile -and (Test-Path $tempVerFile)) {
        Remove-Item $tempVerFile -Force -ErrorAction SilentlyContinue
    }
}
