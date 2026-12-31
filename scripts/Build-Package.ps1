[CmdletBinding()]
param(
    [string]$Version = '0.1'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$buildScript = Join-Path $PSScriptRoot 'Build-Prototype.ps1'
& $buildScript
if ($LASTEXITCODE -ne 0) { throw "Build-Prototype failed with exit code $LASTEXITCODE" }

$exe = Join-Path $root 'build\prototype\AbletonPainter.exe'
$readme = Join-Path $root 'packaging\LIESMICH.txt'
$staging = Join-Path $root 'build\package-staging'
$dist = Join-Path $root 'dist'
$zip = Join-Path $dist "AbletonPainter-Testpaket-v$Version.zip"

if (-not (Test-Path $exe)) { throw "Executable missing: $exe" }
if (-not (Test-Path $readme)) { throw "Package readme missing: $readme" }

if (Test-Path $staging) { Remove-Item -Recurse -Force $staging }
New-Item -ItemType Directory -Force -Path $staging | Out-Null
New-Item -ItemType Directory -Force -Path $dist | Out-Null

Copy-Item $exe (Join-Path $staging 'AbletonPainter.exe')
Copy-Item $readme (Join-Path $staging 'LIESMICH.txt')

if (Test-Path $zip) { Remove-Item -Force $zip }
Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip -CompressionLevel Optimal
Remove-Item -Recurse -Force $staging

$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host "Package: $zip"
Write-Host "SHA256:  $hash"
