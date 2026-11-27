# Builds dist\DropBridge.msix and dist\DropBridge.msixupload from dist\DropBridge\ using Windows SDK makeappx.exe
# and signs it with a test certificate matching the Partner Center publisher (exported as dist\DropBridge-msix.cer).
[CmdletBinding()]
param(
    [string]$Version = '1.1.0.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$staged = Join-Path $root 'dist\DropBridge'
$manifestSrc = Join-Path $root 'packaging\msix\AppxManifest.xml'
$logoSrc = Join-Path $root 'assets\dropbridge.png'
$work = Join-Path $root 'build\msix\staging'
$assetsDir = Join-Path $work 'Assets'
$outMsix = Join-Path $root 'dist\DropBridge.msix'
$outUpload = Join-Path $root 'dist\DropBridge.msixupload'
$outCer = Join-Path $root 'dist\DropBridge-msix.cer'

if (-not (Test-Path (Join-Path $staged 'DropBridgeUI.exe'))) {
    throw "dist\DropBridge\DropBridgeUI.exe not found; run tools\Package-Distributable.ps1 first"
}

$kits = 'C:\Program Files (x86)\Windows Kits\10\bin'
$makeappx = Get-ChildItem $kits -Recurse -Filter 'makeappx.exe' -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match '\\x64\\' } |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName
$signtool = Get-ChildItem $kits -Recurse -Filter 'signtool.exe' -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match '\\x64\\' } |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName

if (-not $makeappx) { throw 'makeappx.exe not found under Windows Kits\10\bin' }
if (-not $signtool) { throw 'signtool.exe not found under Windows Kits\10\bin' }

if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force $assetsDir | Out-Null

# Copy distributable payload except runtime data\
Get-ChildItem $staged | Where-Object { $_.Name -ne 'data' } | ForEach-Object {
    Copy-Item $_.FullName -Destination $work -Recurse -Force
}

# Update manifest version and copy
$manifestXml = (Get-Content $manifestSrc -Raw -Encoding UTF8) -creplace '(?m)^(\s*)Version="[^"]+"', "`$1Version=`"$Version`""
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText((Join-Path $work 'AppxManifest.xml'), $manifestXml, $utf8NoBom)

# Generate required MSIX PNG logos from assets\dropbridge.png
Add-Type -AssemblyName System.Drawing
$srcImg = [System.Drawing.Image]::FromFile($logoSrc)
function Save-ResizedPng([int]$w, [int]$h, [string]$dest) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)
    $side = [Math]::Min($w, $h)
    $pad = [int]($side * 0.12)
    $drawSide = $side - 2 * $pad
    $x = [int](($w - $drawSide) / 2)
    $y = [int](($h - $drawSide) / 2)
    $g.DrawImage($srcImg, $x, $y, $drawSide, $drawSide)
    $g.Dispose()
    $bmp.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
Save-ResizedPng 44 44 (Join-Path $assetsDir 'Square44x44Logo.png')
Save-ResizedPng 150 150 (Join-Path $assetsDir 'Square150x150Logo.png')
Save-ResizedPng 310 150 (Join-Path $assetsDir 'Wide310x150Logo.png')
Save-ResizedPng 50 50 (Join-Path $assetsDir 'StoreLogo.png')
$srcImg.Dispose()

if (Test-Path $outMsix) { Remove-Item $outMsix -Force }
& $makeappx pack /o /d $work /p $outMsix
if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed ($LASTEXITCODE)" }

# Sign with local test certificate matching Partner Center Publisher identity (CN=8BABBFD4-2819-444B-9628-8A6896C1313E)
$publisher = 'CN=8BABBFD4-2819-444B-9628-8A6896C1313E'
$cert = Get-ChildItem Cert:\CurrentUser\My |
    Where-Object { $_.Subject -eq $publisher -and $_.HasPrivateKey } |
    Sort-Object NotAfter -Descending |
    Select-Object -First 1
if (-not $cert) {
    $cert = New-SelfSignedCertificate -Type Custom -Subject $publisher `
        -KeyUsage DigitalSignature -FriendlyName 'DropBridge Partner Center Test Cert' `
        -CertStoreLocation 'Cert:\CurrentUser\My' `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
}
Export-Certificate -Cert $cert -FilePath $outCer -Force | Out-Null

& $signtool sign /fd SHA256 /sha1 $cert.Thumbprint $outMsix
if ($LASTEXITCODE -ne 0) { throw "signtool failed ($LASTEXITCODE)" }

# Generate .msixupload package for Microsoft Store Partner Center submission
Add-Type -AssemblyName System.IO.Compression.FileSystem
$uploadStaging = Join-Path $root 'build\msix\upload_staging'
if (Test-Path $uploadStaging) { Remove-Item $uploadStaging -Recurse -Force }
New-Item -ItemType Directory -Force $uploadStaging | Out-Null
Copy-Item $outMsix (Join-Path $uploadStaging (Split-Path $outMsix -Leaf)) -Force
if (Test-Path $outUpload) { Remove-Item $outUpload -Force }
[System.IO.Compression.ZipFile]::CreateFromDirectory($uploadStaging, $outUpload)
Remove-Item $uploadStaging -Recurse -Force

Write-Host ("msix:       {0} ({1:N2} MB)" -f $outMsix, ((Get-Item $outMsix).Length / 1MB))
Write-Host ("msixupload: {0} ({1:N2} MB)" -f $outUpload, ((Get-Item $outUpload).Length / 1MB))
Write-Host ("msix cert:  {0}" -f $outCer)
