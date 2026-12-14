param(
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$startupDir = [Environment]::GetFolderPath('Startup')
$shortcutPath = Join-Path $startupDir 'GeminiFloatingBallSync.lnk'

if ($Uninstall) {
    if (Test-Path $shortcutPath) {
        Remove-Item -Force $shortcutPath
        Write-Host "Removed startup shortcut: $shortcutPath" -ForegroundColor Green
    } else {
        Write-Host 'No startup shortcut found.' -ForegroundColor Yellow
    }
    exit 0
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$exePath = Join-Path $repoRoot 'dist\GeminiFloatingBall.exe'
if (-not (Test-Path $exePath)) {
    throw "Compiled executable not found at $exePath. Run build.ps1 first."
}

$wsh = New-Object -ComObject WScript.Shell
$sc = $wsh.CreateShortcut($shortcutPath)
$sc.TargetPath = $exePath
$sc.Arguments = '--follow-gemini'
$sc.WorkingDirectory = Split-Path -Parent $exePath
$sc.Description = 'Sync Gemini Floating Ball lifecycle with the official Gemini desktop app'
$sc.Save()

Write-Host "Installed startup sync shortcut: $shortcutPath" -ForegroundColor Green
