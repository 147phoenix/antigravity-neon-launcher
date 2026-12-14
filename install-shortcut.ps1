param(
    [switch]$Desktop = $true,
    [switch]$StartMenu = $true,
    [string]$ShortcutName = "Antigravity"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$ExePath = Join-Path $Root "AntigravityNeonLauncher.exe"
$CustomIcon = Join-Path $Root "antigravity-neon.ico"

if (-not (Test-Path $ExePath)) {
    Write-Host "未检测到 AntigravityNeonLauncher.exe，正在自动编译..." -ForegroundColor Yellow
    & (Join-Path $Root "build.ps1")
}

# 优先使用原版 Antigravity.exe 图标，若想使用彩色星云图标可改为 $CustomIcon
$DefaultAgyExe = Join-Path $env:LOCALAPPDATA "Programs\antigravity\Antigravity.exe"
$IconLocation = if (Test-Path $CustomIcon) { "$CustomIcon,0" } elseif (Test-Path $DefaultAgyExe) { "$DefaultAgyExe,0" } else { "$ExePath,0" }

$WshShell = New-Object -ComObject WScript.Shell

if ($Desktop) {
    $DesktopDir = [Environment]::GetFolderPath("Desktop")
    $DesktopLnk = Join-Path $DesktopDir "$ShortcutName.lnk"
    $Shortcut = $WshShell.CreateShortcut($DesktopLnk)
    $Shortcut.TargetPath = $ExePath
    $Shortcut.WorkingDirectory = $Root
    $Shortcut.IconLocation = $IconLocation
    $Shortcut.Description = "Launch Antigravity with Neon Handwriting Splash & Nebula Logo"
    $Shortcut.Save()
    Write-Host "[OK] 已创建桌面快捷方式: $DesktopLnk" -ForegroundColor Green
}

if ($StartMenu) {
    $ProgramsDir = [Environment]::GetFolderPath("Programs")
    $StartLnk = Join-Path $ProgramsDir "$ShortcutName (Neon Splash).lnk"
    $Shortcut2 = $WshShell.CreateShortcut($StartLnk)
    $Shortcut2.TargetPath = $ExePath
    $Shortcut2.WorkingDirectory = $Root
    $Shortcut2.IconLocation = $IconLocation
    $Shortcut2.Description = "Launch Antigravity with Neon Handwriting Splash & Nebula Logo"
    $Shortcut2.Save()
    Write-Host "[OK] 已创建开始菜单快捷方式: $StartLnk" -ForegroundColor Green
}
