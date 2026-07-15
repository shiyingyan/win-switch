<#
.SYNOPSIS
    Publish WinSwitch as self-contained single-file EXEs for win-x64, win-x86, win-arm64.
.DESCRIPTION
    Builds each RID in Release mode (single-file, self-contained), then copies the
    output EXE to the publish/<rid>/ directory with the established naming convention:
      win-x64   -> WinSwitch.exe
      win-x86   -> WinSwitch-x86.exe
      win-arm64 -> WinSwitch-arm.exe
.PARAMETER Rid
    Publish only the specified RID (e.g. win-x64). Omit to publish all three.
.PARAMETER SkipBuild
    Skip the dotnet publish step (use existing build output).
.EXAMPLE
    .\publish.ps1
    Publish all three platforms.
.EXAMPLE
    .\publish.ps1 -Rid win-x64
    Publish only win-x64.
#>
param(
    [ValidateSet('win-x64', 'win-x86', 'win-arm64')]
    [string]$Rid,
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$project  = Join-Path $repoRoot 'src\WinSwitch\WinSwitch.csproj'
$publishDir = Join-Path $repoRoot 'publish'

# RID -> output EXE name mapping
$targets = [ordered]@{
    'win-x64'   = 'WinSwitch.exe'
    'win-x86'   = 'WinSwitch-x86.exe'
    'win-arm64' = 'WinSwitch-arm.exe'
}

if ($Rid) {
    $targets = [ordered]@{ $Rid = $targets[$Rid] }
}

foreach ($entry in $targets.GetEnumerator()) {
    $rid       = $entry.Key
    $exeName   = $entry.Value
    $outDir    = Join-Path $publishDir $rid
    $destExe   = Join-Path $outDir $exeName

    Write-Host "`n=== $rid ===" -ForegroundColor Cyan

    if (-not $SkipBuild) {
        Write-Host "  Publishing..."
        dotnet publish $project -c Release -r $rid --self-contained true -v minimal
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  BUILD FAILED for $rid" -ForegroundColor Red
            exit 1
        }
    }

    # Locate the published EXE in the intermediate output directory.
    $srcExe = Join-Path $repoRoot "src\WinSwitch\bin\Release\net8.0-windows\$rid\publish\WinSwitch.exe"
    if (-not (Test-Path $srcExe)) {
        Write-Host "  Output not found: $srcExe" -ForegroundColor Red
        exit 1
    }

    # Ensure the destination directory exists.
    if (-not (Test-Path $outDir)) {
        New-Item -ItemType Directory -Path $outDir -Force | Out-Null
    }

    # Remove old EXE/PDB files in the destination.
    Get-ChildItem $outDir -File | Where-Object { $_.Extension -in '.exe', '.pdb' } | Remove-Item -Force

    Copy-Item $srcExe $destExe -Force
    $sizeMB = [math]::Round((Get-Item $destExe).Length / 1MB, 1)
    Write-Host "  Done: $destExe ($sizeMB MB)" -ForegroundColor Green
}

Write-Host "`nAll publishes complete." -ForegroundColor Green
