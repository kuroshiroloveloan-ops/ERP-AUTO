@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

echo ================================================================
echo   DIGIFLOW ERP AUTOMATOR - Khoi dong va Cai dat tu dong
echo ================================================================

REM Go bo chan file tai tu Internet / GitHub / Zalo (Mark-of-the-Web)
powershell -NoProfile -ExecutionPolicy Bypass -Command "Get-ChildItem -Path '%~dp0' -Recurse -File | Unblock-File -ErrorAction SilentlyContinue"

REM Tu dong bien dich neu chua co file .exe hoac ma nguon moi hon
if not exist "%~dp0bin\DigiFlowErpAutomator.exe" (
    echo Dang khoi tao ung dung cho may tinh nay...
    powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
    if errorlevel 1 (
        echo [LOI] Khong the bien dich ung dung. Vui long kiem tra .NET Framework 4.x tren Windows!
        pause
        exit /b 1
    )
) else (
    powershell -NoProfile -ExecutionPolicy Bypass -Command "$exe = Get-Item '%~dp0bin\DigiFlowErpAutomator.exe'; $newestSrc = Get-ChildItem '%~dp0src' -Recurse -Filter '*.cs' | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1; if ($newestSrc -and $newestSrc.LastWriteTimeUtc -gt $exe.LastWriteTimeUtc) { & '%~dp0build.ps1' }"
)

REM Tu dong tao bieu tuong tren Desktop neu chua co
powershell -NoProfile -ExecutionPolicy Bypass -Command "$lnk = Join-Path ([Environment]::GetFolderPath('Desktop')) 'DigiFlow ERP Automator.lnk'; if (-not (Test-Path $lnk)) { $wsh = New-Object -ComObject WScript.Shell; $sc = $wsh.CreateShortcut($lnk); $sc.TargetPath = '%~dp0bin\DigiFlowErpAutomator.exe'; $sc.WorkingDirectory = '%~dp0bin'; $sc.Description = 'Tu dong nhap lieu Don hang Excel vao Workflow ERP iGP'; if (Test-Path '%~dp0assets\app.ico') { $sc.IconLocation = '%~dp0assets\app.ico,0' } else { $sc.IconLocation = '%~dp0bin\DigiFlowErpAutomator.exe,0' }; $sc.Save() }"

start "" "%~dp0bin\DigiFlowErpAutomator.exe"
exit /b 0
