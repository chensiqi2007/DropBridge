# Builds dist\DropBridge-Setup.exe (modern wizard installer + uninstaller)
# embedding dist\DropBridge-portable.zip.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'src\installer\Program.cs'
$payload = Join-Path $root 'dist\DropBridge-portable.zip'
$icon = Join-Path $root 'assets\dropbridge.ico'
$out = Join-Path $root 'dist\DropBridge-Setup.exe'
$csc = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

if (-not (Test-Path $csc)) { throw "in-box C# compiler missing: $csc" }
if (-not (Test-Path $source)) { throw "missing $source" }
if (-not (Test-Path $payload)) { throw "missing $payload; run tools\Package-Distributable.ps1 first" }

$iconArg = @()
if (Test-Path $icon) { $iconArg = @("/win32icon:$icon") }

& $csc /nologo /target:winexe /optimize+ "/out:$out" @iconArg `
    "/resource:$payload,payload.zip" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    $source
if ($LASTEXITCODE -ne 0) { throw "installer compile failed ($LASTEXITCODE)" }

Write-Host ("installer: {0} ({1:N2} MB)" -f $out, ((Get-Item $out).Length / 1MB))
