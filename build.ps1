$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$srcConfig = Join-Path $root 'src\Core\AppConfig.cs'
$srcCaptions = Join-Path $root 'src\SelectionHelper\LiveCaptions.cs'
$srcDashboard = Join-Path $root 'src\SelectionHelper\InsightsDashboard.cs'
$srcBall = Join-Path $root 'src\GeminiFloatingBall.cs'
$srcSelection = Join-Path $root 'src\SelectionHelper\SelectionHelper.cs'
$srcCaptionsJs = Join-Path $root 'src\SelectionHelper\LiveCaptionsWorker.cjs'
$starAsset = Join-Path $root 'assets\gemini_star_body.png'
$vbsScript = Join-Path $root 'scripts\LaunchSilent.vbs'

$distDir = Join-Path $root 'dist'
$distSubDir = Join-Path $distDir 'SelectionHelper'

$fx64 = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx64 'csc.exe'
$wpfDir = Join-Path $fx64 'WPF'

if (-not (Test-Path $csc)) {
    throw ".NET Framework 4.x compiler not found at: $csc"
}

New-Item -ItemType Directory -Force -Path $distSubDir | Out-Null

Write-Host '[1/3] Building GeminiFloatingBall.exe...' -ForegroundColor Cyan
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu `
    "/out:$(Join-Path $distDir 'GeminiFloatingBall.exe')" `
    "/reference:$(Join-Path $wpfDir 'PresentationCore.dll')" `
    "/reference:$(Join-Path $wpfDir 'PresentationFramework.dll')" `
    "/reference:$(Join-Path $wpfDir 'WindowsBase.dll')" `
    "/reference:$(Join-Path $fx64 'System.Xaml.dll')" `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Security.dll `
    /reference:System.Core.dll `
    "/resource:$starAsset,gemini_star_body.png" `
    $srcBall $srcConfig $srcCaptions $srcDashboard

if ($LASTEXITCODE -ne 0) {
    throw "Failed to build GeminiFloatingBall.exe (exit code $LASTEXITCODE)"
}

Write-Host '[2/3] Building SelectionHelper.exe...' -ForegroundColor Cyan
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /platform:anycpu `
    "/out:$(Join-Path $distSubDir 'SelectionHelper.exe')" `
    "/reference:$(Join-Path $wpfDir 'UIAutomationClient.dll')" `
    "/reference:$(Join-Path $wpfDir 'UIAutomationTypes.dll')" `
    "/reference:$(Join-Path $wpfDir 'WindowsBase.dll')" `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Security.dll `
    /reference:System.Core.dll `
    $srcSelection $srcConfig $srcCaptions

if ($LASTEXITCODE -ne 0) {
    throw "Failed to build SelectionHelper.exe (exit code $LASTEXITCODE)"
}

Write-Host '[3/3] Copying runtime scripts...' -ForegroundColor Cyan
Copy-Item -Force $srcCaptionsJs (Join-Path $distSubDir 'LiveCaptionsWorker.cjs')
if (Test-Path $vbsScript) {
    Copy-Item -Force $vbsScript (Join-Path $distDir 'LaunchSilent.vbs')
}

Write-Host "Build succeeded! Output directory: $distDir" -ForegroundColor Green
Write-Host "Launch orb: $(Join-Path $distDir 'GeminiFloatingBall.exe')"
Write-Host "Follow Gemini app: $(Join-Path $distDir 'GeminiFloatingBall.exe') --follow-gemini"
