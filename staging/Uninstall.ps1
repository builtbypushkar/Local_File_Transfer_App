$ErrorActionPreference = "SilentlyContinue"

$installDir = Join-Path $env:LOCALAPPDATA "Programs\LanShare"
$desktopShortcutPath = Join-Path ([Environment]::GetFolderPath("Desktop")) "LAN Share.lnk"
$startMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "LAN Share"
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LanShareApp"

Get-Process -Name "LanShareApp" | Stop-Process -Force
Start-Sleep -Milliseconds 300

Remove-Item -Path $desktopShortcutPath -Force
Remove-Item -Path $startMenuDir -Recurse -Force
Remove-Item -Path $uninstallKey -Recurse -Force
Remove-Item -Path $installDir -Recurse -Force

Write-Host "LAN Share has been uninstalled." -ForegroundColor Yellow
