<#
Simple PowerShell helper to build the app, launch the WPF app, and run tests.
Usage:
  Open PowerShell and run:
    powershell -ExecutionPolicy Bypass -File .\dev_run_and_test.ps1

Options:
  -SkipApp    : don't launch the WPF app (useful when running tests only)
  -InstallDotnet : attempt to install .NET 7 SDK via winget if `dotnet` is missing (requires admin)

#>

param(
    [switch]$SkipApp,
    [switch]$InstallDotnet
)

function Check-DotNet {
    try {
        $v = & dotnet --version 2>$null
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($v)) { return $null }
        return $v.Trim()
    } catch {
        return $null
    }
}

Write-Host "TARA Dev helper starting..." -ForegroundColor Cyan

$dotnet = Check-DotNet
if (-not $dotnet) {
    Write-Warning "dotnet not found on PATH."
    if ($InstallDotnet) {
        Write-Host "Attempting to install .NET 7 SDK via winget (requires admin)..."
        Start-Process -FilePath "winget" -ArgumentList "install --id Microsoft.DotNet.SDK.7 -e --silent" -Wait -NoNewWindow
        $dotnet = Check-DotNet
    }
    if (-not $dotnet) {
        Write-Error "dotnet is not available. Install the .NET 7 SDK and re-run this script. See https://dotnet.microsoft.com/download"
        exit 1
    }
}

Write-Host "dotnet version: $dotnet" -ForegroundColor Green

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host "Building Tara.App..." -ForegroundColor Cyan
dotnet build "src\Tara.App" --no-restore
if ($LASTEXITCODE -ne 0) { Write-Error "Build failed."; exit 2 }

if (-not $SkipApp) {
    Write-Host "Launching app (will open a window). You can close it anytime." -ForegroundColor Cyan
    Start-Process -FilePath "dotnet" -ArgumentList "run --project src\Tara.App" -NoNewWindow
    Start-Sleep -Seconds 2
}

Write-Host "Running tests (will build test project if needed)..." -ForegroundColor Cyan
dotnet test "src\Tara.Tests" --logger "console;verbosity=normal"
$testExit = $LASTEXITCODE

if ($testExit -eq 0) { Write-Host "All tests passed." -ForegroundColor Green } else { Write-Warning "Some tests failed (exit code $testExit)." }

Write-Host "Done." -ForegroundColor Cyan
