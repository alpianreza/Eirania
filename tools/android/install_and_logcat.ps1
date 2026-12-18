<#
.SYNOPSIS
  Installs Eirania_M5_ARM64.apk onto a connected Android ARM64 device via ADB,
  launches com.eirania.studio.app, and captures filtered Unity/EIRANIA logcat.
#>
param(
    [string]$ApkPath = "",
    [string]$LogOut = ""
)

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if ([string]::IsNullOrEmpty($ApkPath)) {
    $ApkPath = Join-Path $repoRoot "unity-project\Builds\Eirania_M5_ARM64.apk"
}
if ([string]::IsNullOrEmpty($LogOut)) {
    $LogOut = Join-Path ([System.IO.Path]::GetTempPath()) "eirania_android_logcat.txt"
}
if (-not (Test-Path $ApkPath)) {
    Write-Error "APK not found: $ApkPath"
    exit 1
}

$adb = $null
$cmd = Get-Command adb -ErrorAction SilentlyContinue
if ($cmd) { $adb = $cmd.Source }
if (-not $adb) {
    $unityAdb = Join-Path $env:ProgramFiles "Unity\Hub\Editor\6000.3.30f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
    if (Test-Path $unityAdb) { $adb = $unityAdb }
}
if (-not $adb) {
    Write-Error "adb.exe not found on PATH or Unity 6000.3.30f1 AndroidPlayer SDK."
    exit 2
}

Write-Host "[1/4] Checking connected ADB devices..."
$devs = & $adb devices | Select-String -Pattern "\tdevice$"
if (-not $devs) {
    Write-Error "No authorized Android device found. Enable USB Debugging and accept the RSA prompt."
    & $adb devices
    exit 3
}
Write-Host $devs

Write-Host "[2/4] Installing $ApkPath ..."
& $adb install -r -d "$ApkPath"
if ($LASTEXITCODE -ne 0) {
    Write-Error "adb install failed (exit $LASTEXITCODE)."
    exit $LASTEXITCODE
}

Write-Host "[3/4] Clearing logcat and launching com.eirania.studio.app ..."
& $adb logcat -c
& $adb shell monkey -p com.eirania.studio.app -c android.intent.category.LAUNCHER 1 | Out-Null

Write-Host "[4/4] Streaming filtered logcat -> $LogOut (press Ctrl+C to stop)..."
& $adb logcat -v time Unity:V EIRANIA:V AndroidRuntime:E CRASH:E "*:S" | Tee-Object -FilePath $LogOut
