param(
    [string]$CertificatePath = (Join-Path $PSScriptRoot "LanSharePublisher.pfx"),
    [string]$CertificatePassword = "lanshare-local",
    [string]$TimestampServer = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $repoRoot "LanShareApp\LanShareApp.csproj"
$publishOut = Join-Path $PSScriptRoot "staging"
$releaseOut = Join-Path $repoRoot "LanShareRelease"

if (Test-Path $publishOut) {
    Remove-Item -Path $publishOut -Recurse -Force
}

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
dotnet publish $proj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $publishOut

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$cert = $null
if (-not [string]::IsNullOrWhiteSpace($CertificatePath) -and (Test-Path $CertificatePath)) {
    $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2(
        $CertificatePath,
        $CertificatePassword,
        [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
}

function Invoke-SignFile {
    param([string]$FilePath)
    if ($null -eq $cert -or -not (Test-Path $FilePath)) {
        return
    }

    if ([string]::IsNullOrWhiteSpace($TimestampServer)) {
        Set-AuthenticodeSignature -FilePath $FilePath -Certificate $cert -HashAlgorithm SHA256 | Out-Null
    }
    else {
        Set-AuthenticodeSignature -FilePath $FilePath -Certificate $cert -HashAlgorithm SHA256 -TimestampServer $TimestampServer | Out-Null
    }
}

$appExe = Join-Path $publishOut "LanShareApp.exe"
Invoke-SignFile -FilePath $appExe

# Keep LanShareRelease synced with the self-contained single-file portable build
if (Test-Path $releaseOut) {
    Remove-Item -Path $releaseOut -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $releaseOut | Out-Null
Copy-Item $appExe $releaseOut -Force
$htmlFile = Join-Path $publishOut "WebClient\mobile-ui.html"
if (Test-Path $htmlFile) {
    New-Item -ItemType Directory -Force -Path (Join-Path $releaseOut "WebClient") | Out-Null
    Copy-Item $htmlFile (Join-Path $releaseOut "WebClient\mobile-ui.html") -Force
    Copy-Item $htmlFile (Join-Path $publishOut "mobile-ui.html") -Force
}

Copy-Item (Join-Path $PSScriptRoot "Install.cmd") $publishOut -Force
Copy-Item (Join-Path $PSScriptRoot "Install.ps1") $publishOut -Force
Copy-Item (Join-Path $PSScriptRoot "Uninstall.ps1") $publishOut -Force

$sedPath = Join-Path $PSScriptRoot "LanShare-SelfContained.sed"
$targetExe = Join-Path $PSScriptRoot "LanShare-Setup.exe"

@"
[Version]
Class=IEXPRESS
SEDVersion=3
[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=1
HideExtractAnimation=0
UseLongFileName=1
InsideCompressed=0
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=Install LAN Share on this Windows PC?
DisplayLicense=
FinishMessage=
TargetName=$targetExe
FriendlyName=LAN Share Setup
AppLaunched=Install.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=
UserQuietInstCmd=
SourceFiles=SourceFiles
[Strings]
FILE0=Install.cmd
FILE1=Install.ps1
FILE2=Uninstall.ps1
FILE3=LanShareApp.exe
FILE4=mobile-ui.html
[SourceFiles]
SourceFiles0=$publishOut
[SourceFiles0]
%FILE0%=
%FILE1%=
%FILE2%=
%FILE3%=
%FILE4%=
"@ | Set-Content -Path $sedPath -Encoding ASCII

$proc = Start-Process -FilePath "iexpress.exe" -ArgumentList "/N", "/Q", $sedPath -Wait -PassThru
if ($proc.ExitCode -ne 0) {
    throw "iexpress failed with exit code $($proc.ExitCode)"
}

Invoke-SignFile -FilePath $targetExe
Write-Host "Built self-contained installer: $targetExe" -ForegroundColor Green
