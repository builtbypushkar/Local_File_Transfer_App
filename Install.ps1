$ErrorActionPreference = "Stop"

$appName = "LAN Share"
$installDir = Join-Path $env:LOCALAPPDATA "Programs\LanShare"
$webClientDir = Join-Path $installDir "WebClient"
$sourceDir = $PSScriptRoot

Write-Host "Installing $appName to $installDir..." -ForegroundColor Cyan

# Stop any running instance cleanly before updating files
Get-Process -Name "LanShareApp" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

New-Item -ItemType Directory -Force -Path $installDir | Out-Null
New-Item -ItemType Directory -Force -Path $webClientDir | Out-Null

$coreFiles = @(
    "LanShareApp.exe",
    "LanShareApp.dll",
    "LanShareApp.deps.json",
    "LanShareApp.runtimeconfig.json"
)

# Remove stale files from prior installs before copying current package files
foreach ($file in $coreFiles) {
    $dest = Join-Path $installDir $file
    if (Test-Path $dest) {
        Remove-Item -Path $dest -Force -ErrorAction SilentlyContinue
    }
}

foreach ($file in $coreFiles) {
    $src = Join-Path $sourceDir $file
    if (Test-Path $src) {
        Copy-Item -Path $src -Destination (Join-Path $installDir $file) -Force
    }
}

$htmlSrc = Join-Path $sourceDir "mobile-ui.html"
if (Test-Path $htmlSrc) {
    Copy-Item -Path $htmlSrc -Destination (Join-Path $webClientDir "mobile-ui.html") -Force
}

$uninstallSrc = Join-Path $sourceDir "Uninstall.ps1"
if (Test-Path $uninstallSrc) {
    Copy-Item -Path $uninstallSrc -Destination (Join-Path $installDir "Uninstall.ps1") -Force
}

$exePath = Join-Path $installDir "LanShareApp.exe"

# Create Desktop and Start Menu shortcuts
$shell = New-Object -ComObject WScript.Shell
$desktopShortcutPath = Join-Path ([Environment]::GetFolderPath("Desktop")) "LAN Share.lnk"
$startMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "LAN Share"
New-Item -ItemType Directory -Force -Path $startMenuDir | Out-Null
$startMenuShortcutPath = Join-Path $startMenuDir "LAN Share.lnk"

foreach ($shortcutPath in @($desktopShortcutPath, $startMenuShortcutPath)) {
    $shortcut = $shell.CreateShortcut($shortcutPath)
    $shortcut.TargetPath = $exePath
    $shortcut.WorkingDirectory = $installDir
    $shortcut.Description = "Offline two-way LAN file sharing"
    $shortcut.Save()
}

# Register in Windows Installed Apps (per-user)
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\LanShareApp"
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty -Path $uninstallKey -Name "DisplayName" -Value "LAN Share"
Set-ItemProperty -Path $uninstallKey -Name "DisplayVersion" -Value "1.0.0"
Set-ItemProperty -Path $uninstallKey -Name "Publisher" -Value "LAN Share"
Set-ItemProperty -Path $uninstallKey -Name "InstallLocation" -Value $installDir
Set-ItemProperty -Path $uninstallKey -Name "UninstallString" -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$installDir\Uninstall.ps1`""
Set-ItemProperty -Path $uninstallKey -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallKey -Name "NoRepair" -Value 1 -Type DWord

# Try opening inbound TCP 5050 in Windows Firewall if running elevated; otherwise ignore silently
try {
    $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if ($isAdmin) {
        netsh advfirewall firewall delete rule name="LAN Share (TCP 5050)" 2>$null | Out-Null
        netsh advfirewall firewall add rule name="LAN Share (TCP 5050)" dir=in action=allow protocol=TCP localport=5050 profile=any | Out-Null
    }
} catch {
}

Write-Host "$appName installed successfully." -ForegroundColor Green
Start-Process -FilePath $exePath -WorkingDirectory $installDir
