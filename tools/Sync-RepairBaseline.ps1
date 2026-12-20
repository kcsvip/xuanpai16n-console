<#
.SYNOPSIS
    Sync the Guard repair baseline (ProgramData\MechrevoConsole\repair) with the
    binaries that were just installed, then rewrite sha256.txt.

.DESCRIPTION
    MechrevoConsoleGuard restores any binary whose SHA256 does not match the
    baseline copy in the repair folder. If an installer upgrades the app but
    leaves the repair folder (and sha256.txt) at the previous version, Guard
    immediately rolls the three executables back to the old build and the
    WinUI console crashes on launch with XamlParseException because the new
    pri/dll set no longer matches the old exe.

    Running this script at the end of setup keeps the baseline in step with the
    freshly installed files.

.PARAMETER AppDir
    Install root (contains Console, TrayOsd, Service). Defaults to the parent
    folder of this script, i.e. <install>\tools\.. .

.PARAMETER DataDir
    ProgramData root for the console. Defaults to
    %ProgramData%\MechrevoConsole.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File Sync-RepairBaseline.ps1 -AppDir "C:\Program Files\MechrevoConsole"
#>
[CmdletBinding()]
param(
    [string]$AppDir,
    [string]$DataDir
)

$ErrorActionPreference = 'Stop'

if (-not $AppDir -or $AppDir.Trim() -eq '') {
    $AppDir = Split-Path -Parent (Split-Path -Parent $PSCommandPath)
}
if (-not $DataDir -or $DataDir.Trim() -eq '') {
    $DataDir = Join-Path $env:ProgramData 'MechrevoConsole'
}

$repairDir = Join-Path $DataDir 'repair'
$logDir    = Join-Path $DataDir 'logs'
$logFile   = Join-Path $logDir 'repair-sync.log'

New-Item -ItemType Directory -Force -Path $repairDir | Out-Null
New-Item -ItemType Directory -Force -Path $logDir | Out-Null

function Write-SyncLog {
    param([string]$Level, [string]$Message)
    $line = '{0} [{1}] {2}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Level, $Message
    try { Add-Content -LiteralPath $logFile -Value $line -Encoding UTF8 -ErrorAction Stop } catch { }
    Write-Host $line
}

# name -> source path in the install tree
$targets = [ordered]@{
    'Mechrevo.Console.exe' = Join-Path $AppDir 'Console\Mechrevo.Console.exe'
    'Mechrevo.TrayOsd.exe' = Join-Path $AppDir 'TrayOsd\Mechrevo.TrayOsd.exe'
    'Mechrevo.Service.exe' = Join-Path $AppDir 'Service\Mechrevo.Service.exe'
}

Write-SyncLog 'INFO' ('SYNC_START app={0} repair={1}' -f $AppDir, $repairDir)

$synced = @()
foreach ($name in $targets.Keys) {
    $src = $targets[$name]
    if (-not (Test-Path -LiteralPath $src)) {
        Write-SyncLog 'WARN' ('EXE_MISSING exe={0} path={1} action=skip' -f $name, $src)
        continue
    }
    $dst = Join-Path $repairDir $name
    try {
        Copy-Item -LiteralPath $src -Destination $dst -Force -ErrorAction Stop
        $synced += $name
    }
    catch {
        Write-SyncLog 'ERROR' ('EXE_COPY_FAILED exe={0} error={1}' -f $name, $_.Exception.Message)
        exit 2
    }
}

if ($synced.Count -eq 0) {
    Write-SyncLog 'ERROR' 'NO_EXE_SYNCED action=abort'
    exit 3
}

# Rewrite sha256.txt in the format Guard expects:
#   Name  HASH  FullPath
$lines = @('# repair baseline sha256 ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
foreach ($name in $targets.Keys) {
    $p = Join-Path $repairDir $name
    if (-not (Test-Path -LiteralPath $p)) { continue }
    $hash = (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash
    $lines += ('{0}  {1}  {2}' -f $name, $hash, $p)
}
$shaFile = Join-Path $repairDir 'sha256.txt'
Set-Content -LiteralPath $shaFile -Value $lines -Encoding UTF8
Write-SyncLog 'INFO' ('SHA256_WRITTEN file={0} entries={1}' -f $shaFile, ($lines.Count - 1))

foreach ($name in $synced) {
    $exe = Join-Path $repairDir $name
    $ver = try { (Get-Item -LiteralPath $exe).VersionInfo.FileVersion } catch { 'unknown' }
    Write-SyncLog 'INFO' ('BASELINE_SYNCED exe={0} version={1}' -f $name, $ver)
}

Write-SyncLog 'INFO' 'SYNC_DONE'
exit 0
