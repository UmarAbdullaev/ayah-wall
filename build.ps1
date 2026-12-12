# Builds AyahWall.exe with the C# compiler that ships with Windows (.NET Framework 4.8).
# Nothing to install. Run:  powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$fw  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force $out | Out-Null

& "$fw\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:"$out\AyahWall.exe" `
    /win32icon:"$PSScriptRoot\assets\icon.ico" `
    /lib:"$wpf" `
    /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:System.Xaml.dll `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll `
    (Get-ChildItem (Join-Path $PSScriptRoot 'src') -Filter *.cs | ForEach-Object FullName)
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
Write-Host "Built $out\AyahWall.exe"
