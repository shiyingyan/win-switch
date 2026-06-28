$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$InstallDir = Join-Path $env:LOCALAPPDATA 'dotnet'
Write-Host "Installing .NET 8 SDK to $InstallDir ..."
$script = Invoke-WebRequest -UseBasicParsing 'https://dot.net/v1/dotnet-install.ps1'
& ([scriptblock]::Create($script)) -Channel 8.0 -InstallDir $InstallDir
Write-Host "DONE"
