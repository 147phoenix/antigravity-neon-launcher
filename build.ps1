$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$WpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not (Test-Path $Csc)) {
    throw "未找到 Windows 内置 C# 编译器: $Csc"
}

Write-Host "[1/3] 正在编译图标生成器..." -ForegroundColor Cyan
& $Csc /nologo /optimize+ /r:System.Drawing.dll /out:"$Root\IconGen.exe" "$Root\src\IconGen.cs"

Write-Host "[2/3] 正在生成星云流光图标 antigravity-neon.ico..." -ForegroundColor Cyan
& "$Root\IconGen.exe" "$Root\antigravity-neon.ico"
Remove-Item "$Root\IconGen.exe" -Force -ErrorAction SilentlyContinue

Write-Host "[3/3] 正在编译 AntigravityNeonLauncher.exe..." -ForegroundColor Cyan
& $Csc /nologo /optimize+ /target:winexe `
    /win32icon:"$Root\antigravity-neon.ico" `
    /r:"$WpfDir\PresentationFramework.dll" `
    /r:"$WpfDir\PresentationCore.dll" `
    /r:"$WpfDir\WindowsBase.dll" `
    /r:System.Xaml.dll `
    /out:"$Root\AntigravityNeonLauncher.exe" `
    "$Root\src\AntigravityNeonWrite.cs"

Write-Host "编译完成: $Root\AntigravityNeonLauncher.exe" -ForegroundColor Green
