# Trusts the local LAN Share Publisher certificate on this Windows user account
# so signed executables show Status = Valid in Windows Explorer and PowerShell.
$cerPath = Join-Path $PSScriptRoot "LanSharePublisher.cer"
if (-not (Test-Path $cerPath)) {
    throw "Certificate file not found: $cerPath"
}

Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\CurrentUser\Root" | Out-Null
Import-Certificate -FilePath $cerPath -CertStoreLocation "Cert:\CurrentUser\TrustedPublisher" | Out-Null
Write-Host "Trusted LAN Share Publisher certificate for current user." -ForegroundColor Green
