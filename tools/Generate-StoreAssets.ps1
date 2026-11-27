# Generates official Microsoft Store listing images and screenshots
# into packaging\store_assets\
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$outDir = Join-Path $root 'packaging\store_assets'
$logoSrc = Join-Path $root 'assets\dropbridge.png'

if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Force $outDir | Out-Null }
Add-Type -AssemblyName System.Drawing

$srcLogo = [System.Drawing.Image]::FromFile($logoSrc)

function New-Canvas([int]$w, [int]$h) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    return @{ Bitmap = $bmp; Graphics = $g }
}

function Save-Image($canvas, [string]$fileName) {
    $path = Join-Path $outDir $fileName
    $canvas.Graphics.Dispose()
    $canvas.Bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $canvas.Bitmap.Dispose()
    Write-Host ("Generated: {0}" -f $fileName)
}

function Draw-GradientBackground($g, [int]$w, [int]$h, [System.Drawing.Color]$c1, [System.Drawing.Color]$c2) {
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $c1, $c2, 45.0)
    $g.FillRectangle($brush, $rect)
    $brush.Dispose()
}

# 1. 1:1 App Tiles (300x300, 150x150, 71x71)
foreach ($size in @(300, 150, 71)) {
    $c = New-Canvas $size $size
    $c.Graphics.Clear([System.Drawing.Color]::FromArgb(245, 245, 247))
    $pad = [int]($size * 0.12)
    $drawW = $size - 2 * $pad
    $c.Graphics.DrawImage($srcLogo, $pad, $pad, $drawW, $drawW)
    Save-Image $c ("AppTile_{0}x{0}.png" -f $size)
}

# 2. 1:1 Square Artwork (1080x1080)
$cSquare = New-Canvas 1080 1080
Draw-GradientBackground $cSquare.Graphics 1080 1080 `
    ([System.Drawing.Color]::FromArgb(248, 249, 250)) `
    ([System.Drawing.Color]::FromArgb(226, 232, 240))
# Inner rounded card
$cardBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$cSquare.Graphics.FillEllipse($cardBrush, 240, 240, 600, 600)
$cardBrush.Dispose()
$cSquare.Graphics.DrawImage($srcLogo, 300, 300, 480, 480)
Save-Image $cSquare "SquareArt_1080x1080.png"

# 3. 9:16 Poster Artwork (720x1080) - Must be suitable for Xbox & Win 10/11
$cPoster = New-Canvas 720 1080
Draw-GradientBackground $cPoster.Graphics 720 1080 `
    ([System.Drawing.Color]::FromArgb(28, 28, 30)) `
    ([System.Drawing.Color]::FromArgb(15, 23, 42))
# Center glowing orb
$glowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(30, 0, 122, 255))
$cPoster.Graphics.FillEllipse($glowBrush, 110, 240, 500, 500)
$glowBrush.Dispose()
$whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$cPoster.Graphics.FillEllipse($whiteBrush, 210, 340, 300, 300)
$whiteBrush.Dispose()
$cPoster.Graphics.DrawImage($srcLogo, 245, 375, 230, 230)
# Bottom title
$fontTitle = New-Object System.Drawing.Font("Segoe UI", 36, [System.Drawing.FontStyle]::Bold)
$fontSub = New-Object System.Drawing.Font("Microsoft YaHei", 18, [System.Drawing.FontStyle]::Regular)
$textBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$textSubBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(200, 200, 205))
$cPoster.Graphics.DrawString("DropBridge", $fontTitle, $textBrush, 225, 700)
$cPoster.Graphics.DrawString("隔空投送 · Windows 与 iPhone 双向互传", $fontSub, $textSubBrush, 160, 770)
$fontTitle.Dispose()
$fontSub.Dispose()
$textBrush.Dispose()
$textSubBrush.Dispose()
Save-Image $cPoster "PosterArt_720x1080.png"

# 4. 16:9 Super Hero Artwork (1920x1080) - Microsoft Store guidelines: MUST NOT contain product title!
$cHero = New-Canvas 1920 1080
Draw-GradientBackground $cHero.Graphics 1920 1080 `
    ([System.Drawing.Color]::FromArgb(10, 15, 29)) `
    ([System.Drawing.Color]::FromArgb(24, 38, 70))
# Abstract AirDrop ripple waves
$penWave = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(40, 0, 122, 255), 4)
for ($r = 200; $r -le 900; $r += 120) {
    $cHero.Graphics.DrawEllipse($penWave, 960 - $r, 540 - $r, $r * 2, $r * 2)
}
$penWave.Dispose()
$heroCircle = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$cHero.Graphics.FillEllipse($heroCircle, 840, 420, 240, 240)
$heroCircle.Dispose()
$cHero.Graphics.DrawImage($srcLogo, 870, 450, 180, 180)
Save-Image $cHero "SuperHeroArt_1920x1080.png"

# 5. Screenshots (1920x1080)
function Draw-ScreenshotFrame([string]$title, [string]$subtitle, [string]$card1, [string]$card2, [string]$card3, [string]$outFile) {
    $c = New-Canvas 1920 1080
    Draw-GradientBackground $c.Graphics 1920 1080 `
        ([System.Drawing.Color]::FromArgb(245, 245, 247)) `
        ([System.Drawing.Color]::FromArgb(232, 235, 240))
    
    # Top Banner Header
    $fMain = New-Object System.Drawing.Font("Microsoft YaHei", 34, [System.Drawing.FontStyle]::Bold)
    $fDesc = New-Object System.Drawing.Font("Microsoft YaHei", 18, [System.Drawing.FontStyle]::Regular)
    $bDark = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(28, 28, 30))
    $bMuted = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(110, 110, 115))
    $bBlue = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(0, 122, 255))
    
    # Logo pill on top left
    $pillBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $c.Graphics.FillRectangle($pillBrush, 100, 60, 240, 52)
    $pillBrush.Dispose()
    $c.Graphics.DrawImage($srcLogo, 112, 68, 36, 36)
    $fTag = New-Object System.Drawing.Font("Segoe UI", 16, [System.Drawing.FontStyle]::Bold)
    $c.Graphics.DrawString("DropBridge", $fTag, $bDark, 155, 72)
    $fTag.Dispose()

    $c.Graphics.DrawString($title, $fMain, $bDark, 100, 130)
    $c.Graphics.DrawString($subtitle, $fDesc, $bMuted, 100, 195)
    
    # Main App Window Simulation Card (1720 x 740)
    $winRect = New-Object System.Drawing.Rectangle(100, 260, 1720, 740)
    $winBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $c.Graphics.FillRectangle($winBrush, $winRect)
    $winBrush.Dispose()
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(220, 220, 225), 2)
    $c.Graphics.DrawRectangle($borderPen, $winRect)
    $borderPen.Dispose()
    
    # Window Title Bar (Mac-like dots + title)
    $dotRed = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 95, 87))
    $dotYellow = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(254, 188, 46))
    $dotGreen = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(40, 200, 64))
    $c.Graphics.FillEllipse($dotRed, 130, 288, 14, 14)
    $c.Graphics.FillEllipse($dotYellow, 154, 288, 14, 14)
    $c.Graphics.FillEllipse($dotGreen, 178, 288, 14, 14)
    $dotRed.Dispose(); $dotYellow.Dispose(); $dotGreen.Dispose()
    
    # Content Columns inside Window
    $fColH = New-Object System.Drawing.Font("Microsoft YaHei", 20, [System.Drawing.FontStyle]::Bold)
    $fColB = New-Object System.Drawing.Font("Microsoft YaHei", 15, [System.Drawing.FontStyle]::Regular)
    $fBadge = New-Object System.Drawing.Font("Segoe UI", 12, [System.Drawing.FontStyle]::Bold)

    $cards = @($card1, $card2, $card3)
    $colors = @([System.Drawing.Color]::FromArgb(240, 247, 255), [System.Drawing.Color]::FromArgb(245, 245, 247), [System.Drawing.Color]::FromArgb(242, 252, 245))
    $borders = @([System.Drawing.Color]::FromArgb(0, 122, 255), [System.Drawing.Color]::FromArgb(200, 200, 205), [System.Drawing.Color]::FromArgb(52, 199, 89))

    for ($i = 0; $i -lt 3; $i++) {
        $x = 150 + $i * 550
        $y = 350
        $w = 510
        $h = 590
        $bgB = New-Object System.Drawing.SolidBrush($colors[$i])
        $c.Graphics.FillRectangle($bgB, $x, $y, $w, $h)
        $bgB.Dispose()
        $pB = New-Object System.Drawing.Pen($borders[$i], 2)
        $c.Graphics.DrawRectangle($pB, $x, $y, $w, $h)
        $pB.Dispose()

        # Content text lines
        $lines = $cards[$i] -split "`n"
        $c.Graphics.DrawString($lines[0], $fColH, $bDark, $x + 25, $y + 35)
        $cy = $y + 90
        for ($j = 1; $j -lt $lines.Length; $j++) {
            $c.Graphics.DrawString($lines[$j], $fColB, $bMuted, $x + 25, $cy)
            $cy += 38
        }
    }

    $fMain.Dispose(); $fDesc.Dispose(); $bDark.Dispose(); $bMuted.Dispose(); $bBlue.Dispose()
    $fColH.Dispose(); $fColB.Dispose(); $fBadge.Dispose()
    Save-Image $c $outFile
}

Draw-ScreenshotFrame `
    "极速双向隔空投送 · 100% 本地无线直连" `
    "Windows 与 iPhone / iPad / Mac 互传文件无障碍，无需手机安装任何 App，不走云端服务器" `
    "双向高速传输`n✔ 电脑 ➔ 手机秒速直发`n✔ 手机 ➔ 电脑原生接收`n✔ 实测 100+ MB/s 吞吐能力`n✔ 零云端依赖，绝对私密" `
    "原生系统无缝体验`n✔ 完美支持实况照片 (Live Photo)`n✔ 收到照片一键复制到剪贴板`n✔ 自动保存到指定文件夹`n✔ Windows 通知与中央弹窗" `
    "硬件生态深度优化`n✔ RTL8821CU / RTL8811CU`n✔ 自动 BLE 唤醒附近 iPhone`n✔ 原生 5GHz 高速频道直连`n✔ 驱动一键可逆安装与恢复" `
    "Screenshot1_Overview_1920x1080.png"

Draw-ScreenshotFrame `
    "电脑 ➔ 手机反向投送 · 拖拽即投" `
    "桌面端选择或直接拖拽文件，自动探测附近 Apple 设备，一键安全送达" `
    "拖拽极速发送`n✔ 支持单文件或批量文件`n✔ 自动识别视频、照片与归档`n✔ 智能跳过重复压缩加速`n✔ 实时传输速率与 ETA 进度" `
    "附近设备实时发现`n✔ 苹果官方 AirDrop 协议对齐`n✔ 自动嗅探附近 iPhone/iPad`n✔ 一键点击选择目标设备`n✔ 匿名安全握手直通" `
    "系统级右键集成`n✔ 支持添加到「发送到」菜单`n✔ 资源管理器右键直接投送`n✔ 托盘快捷投送入口`n✔ 全程不抢焦点平滑进行" `
    "Screenshot2_SendFiles_1920x1080.png"

Draw-ScreenshotFrame `
    "智能接收管理 · 照片与文件独立设置" `
    "收到投送中央无缝弹窗，照片与普通文件独立管理，支持自动打开与一键复制" `
    "中央悬浮弹窗`n✔ 现代化无边框圆角卡片`n✔ 8 秒自动淡出，悬停暂停`n✔ 照片缩略图直接预览`n✔ 多文件智能归拢显示" `
    "照片与文件分开管理`n✔ 照片自动打开 (可独立开关)`n✔ 普通文件自动打开开关`n✔ 自动打开目标文件夹开关`n✔ 自动生成实况图单图副本" `
    "安全拦截防护`n✔ 自动识别可执行文件高危格式`n✔ 强制拦截 .exe/.bat/.cmd`n✔ 纯净无后台残留`n✔ 自定义接收保存目录" `
    "Screenshot3_ReceiveSettings_1920x1080.png"

Draw-ScreenshotFrame `
    "现代苹果风设计 · 深浅模式自适应" `
    "原生现代化托盘小窗、右键圆角菜单与高清晰度 DPI 适配，与 Windows 11 浑然一体" `
    "现代托盘小窗`n✔ 单击托盘弹出状态卡片`n✔ 附近 iPhone 一键 BLE 唤醒`n✔ 最近传输历史即时查看`n✔ 常用开关快捷掌控" `
    "高分屏极致清晰`n✔ 启用 Per-Monitor V2 DPI`n✔ 100%–200% 缩放无发糊`n✔ 精雕细琢 1:1 像素渲染`n✔ 原生 macOS/Win11 精准配色" `
    "深浅色无缝跟随`n✔ 自动跟随系统主题切换`n✔ 优雅夜间暗黑卡片风格`n✔ 微软商店 MSIX 规范打包`n✔ 绿色纯净，开机静默常驻" `
    "Screenshot4_TrayFlyout_1920x1080.png"

$srcLogo.Dispose()
Write-Host "All Microsoft Store assets and screenshots generated successfully in packaging\store_assets\"

# Also generate English screenshots and poster into packaging\store_assets\en\
$outDirEn = Join-Path $root 'packaging\store_assets\en'
if (-not (Test-Path $outDirEn)) { New-Item -ItemType Directory -Force $outDirEn | Out-Null }
$srcLogoEn = [System.Drawing.Image]::FromFile($logoSrc)

function Save-ImageEn($canvas, [string]$fileName) {
    $path = Join-Path $outDirEn $fileName
    $canvas.Graphics.Dispose()
    $canvas.Bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $canvas.Bitmap.Dispose()
    Write-Host ("Generated EN: {0}" -f $fileName)
}

# Poster Art EN (720x1080)
$cPosterEn = New-Canvas 720 1080
Draw-GradientBackground $cPosterEn.Graphics 720 1080 `
    ([System.Drawing.Color]::FromArgb(28, 28, 30)) `
    ([System.Drawing.Color]::FromArgb(15, 23, 42))
$glowBrushEn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(30, 0, 122, 255))
$cPosterEn.Graphics.FillEllipse($glowBrushEn, 110, 240, 500, 500)
$glowBrushEn.Dispose()
$whiteBrushEn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$cPosterEn.Graphics.FillEllipse($whiteBrushEn, 210, 340, 300, 300)
$whiteBrushEn.Dispose()
$cPosterEn.Graphics.DrawImage($srcLogoEn, 245, 375, 230, 230)
$fontTitleEn = New-Object System.Drawing.Font("Segoe UI", 38, [System.Drawing.FontStyle]::Bold)
$fontSubEn = New-Object System.Drawing.Font("Segoe UI", 16, [System.Drawing.FontStyle]::Regular)
$textBrushEn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$textSubBrushEn = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(200, 200, 205))
$cPosterEn.Graphics.DrawString("DropBridge", $fontTitleEn, $textBrushEn, 230, 700)
$cPosterEn.Graphics.DrawString("AirDrop for Windows & iPhone", $fontSubEn, $textSubBrushEn, 200, 770)
$fontTitleEn.Dispose(); $fontSubEn.Dispose(); $textBrushEn.Dispose(); $textSubBrushEn.Dispose()
Save-ImageEn $cPosterEn "PosterArt_720x1080.png"

# Screenshots EN (1920x1080)
function Draw-ScreenshotFrameEn([string]$title, [string]$subtitle, [string]$card1, [string]$card2, [string]$card3, [string]$outFile) {
    $c = New-Canvas 1920 1080
    Draw-GradientBackground $c.Graphics 1920 1080 `
        ([System.Drawing.Color]::FromArgb(245, 245, 247)) `
        ([System.Drawing.Color]::FromArgb(232, 235, 240))
    $fMain = New-Object System.Drawing.Font("Segoe UI", 30, [System.Drawing.FontStyle]::Bold)
    $fDesc = New-Object System.Drawing.Font("Segoe UI", 16, [System.Drawing.FontStyle]::Regular)
    $bDark = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(28, 28, 30))
    $bMuted = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(110, 110, 115))
    
    $pillBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $c.Graphics.FillRectangle($pillBrush, 100, 60, 240, 52)
    $pillBrush.Dispose()
    $c.Graphics.DrawImage($srcLogoEn, 112, 68, 36, 36)
    $fTag = New-Object System.Drawing.Font("Segoe UI", 16, [System.Drawing.FontStyle]::Bold)
    $c.Graphics.DrawString("DropBridge", $fTag, $bDark, 155, 72)
    $fTag.Dispose()

    $c.Graphics.DrawString($title, $fMain, $bDark, 100, 130)
    $c.Graphics.DrawString($subtitle, $fDesc, $bMuted, 100, 195)
    
    $winRect = New-Object System.Drawing.Rectangle(100, 260, 1720, 740)
    $winBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $c.Graphics.FillRectangle($winBrush, $winRect)
    $winBrush.Dispose()
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(220, 220, 225), 2)
    $c.Graphics.DrawRectangle($borderPen, $winRect)
    $borderPen.Dispose()
    
    $dotRed = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 95, 87))
    $dotYellow = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(254, 188, 46))
    $dotGreen = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(40, 200, 64))
    $c.Graphics.FillEllipse($dotRed, 130, 288, 14, 14)
    $c.Graphics.FillEllipse($dotYellow, 154, 288, 14, 14)
    $c.Graphics.FillEllipse($dotGreen, 178, 288, 14, 14)
    $dotRed.Dispose(); $dotYellow.Dispose(); $dotGreen.Dispose()
    
    $fColH = New-Object System.Drawing.Font("Segoe UI", 18, [System.Drawing.FontStyle]::Bold)
    $fColB = New-Object System.Drawing.Font("Segoe UI", 14, [System.Drawing.FontStyle]::Regular)

    $cards = @($card1, $card2, $card3)
    $colors = @([System.Drawing.Color]::FromArgb(240, 247, 255), [System.Drawing.Color]::FromArgb(245, 245, 247), [System.Drawing.Color]::FromArgb(242, 252, 245))
    $borders = @([System.Drawing.Color]::FromArgb(0, 122, 255), [System.Drawing.Color]::FromArgb(200, 200, 205), [System.Drawing.Color]::FromArgb(52, 199, 89))

    for ($i = 0; $i -lt 3; $i++) {
        $x = 150 + $i * 550
        $y = 350
        $w = 510
        $h = 590
        $bgB = New-Object System.Drawing.SolidBrush($colors[$i])
        $c.Graphics.FillRectangle($bgB, $x, $y, $w, $h)
        $bgB.Dispose()
        $pB = New-Object System.Drawing.Pen($borders[$i], 2)
        $c.Graphics.DrawRectangle($pB, $x, $y, $w, $h)
        $pB.Dispose()

        $lines = $cards[$i] -split "`n"
        $c.Graphics.DrawString($lines[0], $fColH, $bDark, $x + 25, $y + 35)
        $cy = $y + 90
        for ($j = 1; $j -lt $lines.Length; $j++) {
            $c.Graphics.DrawString($lines[$j], $fColB, $bMuted, $x + 25, $cy)
            $cy += 36
        }
    }

    $fMain.Dispose(); $fDesc.Dispose(); $bDark.Dispose(); $bMuted.Dispose()
    $fColH.Dispose(); $fColB.Dispose()
    Save-ImageEn $c $outFile
}

Draw-ScreenshotFrameEn `
    "Lightning-Fast Bidirectional AirDrop · 100% Local Wireless P2P" `
    "Seamless file transfers between Windows and iPhone / iPad / Mac with zero iOS apps and zero cloud relays" `
    "Bidirectional High Speed`n✔ PC ➔ iPhone instant transfer`n✔ iPhone ➔ PC native receive`n✔ 100+ MB/s link capability`n✔ Complete privacy, zero cloud" `
    "Seamless Apple Integration`n✔ Full Live Photo support`n✔ 1-Click copy photos to clipboard`n✔ Auto-save to chosen folder`n✔ Windows notifications & popup" `
    "Optimized Hardware Ecosystem`n✔ RTL8821CU / RTL8811CU`n✔ Automatic BLE wake pulse`n✔ Native 5 GHz channel direct link`n✔ 1-Click reversible driver setup" `
    "Screenshot1_Overview_1920x1080.png"

Draw-ScreenshotFrameEn `
    "PC ➔ iPhone Reverse Sending · Drag & Drop" `
    "Drop files into the app window, automatically detect nearby Apple devices, and send in seconds" `
    "Fast Drag & Drop Sending`n✔ Single or batch file transfer`n✔ Smart photo & video detection`n✔ Automatic precompression bypass`n✔ Live MB/s speed and ETA" `
    "Real-Time Device Discovery`n✔ Compliant with AirDrop protocol`n✔ Proactively discovers iPhones`n✔ 1-Click target selection`n✔ Secure anonymous handshake" `
    "Context Menu Integration`n✔ Windows Send To shortcut support`n✔ Explorer right-click integration`n✔ Tray quick send menu`n✔ Non-intrusive background flow" `
    "Screenshot2_SendFiles_1920x1080.png"

Draw-ScreenshotFrameEn `
    "Smart File Reception · Independent Settings for Photos & Files" `
    "Floating center card on delivery, independent preferences for photos vs. files, and safety blocking" `
    "Central Floating Popup`n✔ Modern borderless card`n✔ 8s auto-close, hover pause`n✔ Instant photo thumbnail`n✔ Batch delivery consolidation" `
    "Independent File Control`n✔ Auto-open photo option`n✔ Auto-open file option`n✔ Auto-open folder option`n✔ Automatic still JPEG generation" `
    "Built-In Safety Shield`n✔ Executable format detection`n✔ Blocks .exe/.bat/.cmd risks`n✔ Clean portable operation`n✔ Custom download destination" `
    "Screenshot3_ReceiveSettings_1920x1080.png"

Draw-ScreenshotFrameEn `
    "Modern Apple-Inspired Design · Seamless Theme Adaptation" `
    "Native taskbar flyout card, rounded context menus, and Per-Monitor V2 DPI awareness" `
    "Modern Taskbar Flyout`n✔ Click tray to view status card`n✔ 1-Click BLE wake pulse`n✔ Recent 3 transfer history`n✔ Fast toggle of common options" `
    "Razor-Sharp on High DPI`n✔ Per-Monitor V2 DPI Awareness`n✔ 100%–200% scaling clarity`n✔ 1:1 pixel crispness`n✔ macOS & Win11 palette harmony" `
    "Dark & Light Auto-Switch`n✔ Follows system theme mode`n✔ Elegant dark theme palette`n✔ Official MSIX packaging`n✔ Silent background startup" `
    "Screenshot4_TrayFlyout_1920x1080.png"

$srcLogoEn.Dispose()
Write-Host "All Microsoft Store assets and screenshots (ZH & EN) generated successfully!"
