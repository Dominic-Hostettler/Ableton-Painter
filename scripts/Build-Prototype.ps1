[CmdletBinding()]
param(
    [string]$OutputDir = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $PSScriptRoot '..\build\prototype'
}

$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$source = Join-Path $root 'src\AbletonPainter.Prototype\Program.cs'
$manifest = Join-Path $root 'src\AbletonPainter.Prototype\app.manifest'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$references = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.0'

if (-not (Test-Path $compiler)) { throw ".NET Framework compiler not found: $compiler" }
if (-not (Test-Path $source)) { throw "Source file not found: $source" }
if (-not (Test-Path $manifest)) { throw "Manifest not found: $manifest" }

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$output = Join-Path (Resolve-Path $OutputDir) 'AbletonPainter.exe'

& $compiler `
    -nologo `
    -target:winexe `
    -platform:x64 `
    -optimize+ `
    -out:$output `
    -win32manifest:$manifest `
    -reference:System.dll `
    -reference:System.Drawing.dll `
    -reference:System.Windows.Forms.dll `
    -reference:System.Web.Extensions.dll `
    -reference:(Join-Path $references 'UIAutomationClient.dll') `
    -reference:(Join-Path $references 'UIAutomationTypes.dll') `
    -reference:(Join-Path $references 'WindowsBase.dll') `
    $source

if ($LASTEXITCODE -ne 0) { throw "csc failed with exit code $LASTEXITCODE" }
Write-Host "Built $output"
