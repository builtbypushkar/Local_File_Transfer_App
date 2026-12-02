param(
    [string]$CertificatePath = (Join-Path $PSScriptRoot "LanSharePublisher.pfx"),
    [string]$CertificatePassword = "lanshare-local",
    [string]$TimestampServer = "",
    [string]$OutputInstallerPath = (Join-Path $PSScriptRoot "LanShare-Setup.exe"),
    [string]$PortableOutputDir = "",
    [switch]$NoRestore,
    [switch]$SkipSigning
)

$ErrorActionPreference = "Stop"

$localProj = Join-Path $PSScriptRoot "LanShareApp\LanShareApp.csproj"
$siblingProj = Join-Path (Split-Path -Parent $PSScriptRoot) "LanShareApp\LanShareApp.csproj"
$proj = if (Test-Path $localProj) { $localProj } elseif (Test-Path $siblingProj) { $siblingProj } else {
    throw "Could not find LanShareApp.csproj at '$localProj' or '$siblingProj'."
}

if ([string]::IsNullOrWhiteSpace($PortableOutputDir)) {
    $siblingRelease = Join-Path (Split-Path -Parent $PSScriptRoot) "LanShareRelease"
    $PortableOutputDir = if (Test-Path $siblingRelease) { $siblingRelease } else { Join-Path $PSScriptRoot "dist" }
}

$publishOut = Join-Path $PSScriptRoot "staging"
$sedPath = Join-Path $PSScriptRoot "LanShare-SelfContained.sed"

if (Test-Path $publishOut) {
    Remove-Item -Path $publishOut -Recurse -Force
}

$cert = $null
if (-not $SkipSigning -and -not [string]::IsNullOrWhiteSpace($CertificatePath) -and (Test-Path $CertificatePath)) {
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
        $sig = Set-AuthenticodeSignature -FilePath $FilePath -Certificate $cert -HashAlgorithm SHA256
    }
    else {
        $sig = Set-AuthenticodeSignature -FilePath $FilePath -Certificate $cert -HashAlgorithm SHA256 -TimestampServer $TimestampServer
    }

    Write-Host "Signed $FilePath ($($sig.Status))" -ForegroundColor DarkGray
}

try {
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
    $publishArgs = @(
        "publish", $proj,
        "-c", "Release",
        "-r", "win-x64",
        "--self-contained", "true",
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-p:EnableCompressionInSingleFile=true",
        "-o", $publishOut
    )
    if ($NoRestore) {
        $publishArgs += "--no-restore"
    }

    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE"
    }

    $appExe = Join-Path $publishOut "LanShareApp.exe"
    Invoke-SignFile -FilePath $appExe

    # Sync standalone portable single-file build
    if (Test-Path $PortableOutputDir) {
        Remove-Item -Path $PortableOutputDir -Recurse -Force
    }
    New-Item -ItemType Directory -Force -Path $PortableOutputDir | Out-Null
    Copy-Item $appExe $PortableOutputDir -Force

    $htmlFile = Join-Path $publishOut "WebClient\mobile-ui.html"
    if (Test-Path $htmlFile) {
        New-Item -ItemType Directory -Force -Path (Join-Path $PortableOutputDir "WebClient") | Out-Null
        Copy-Item $htmlFile (Join-Path $PortableOutputDir "WebClient\mobile-ui.html") -Force
        Copy-Item $htmlFile (Join-Path $publishOut "mobile-ui.html") -Force
    }

    Copy-Item (Join-Path $PSScriptRoot "Install.cmd") $publishOut -Force
    Copy-Item (Join-Path $PSScriptRoot "Install.ps1") $publishOut -Force
    Copy-Item (Join-Path $PSScriptRoot "Uninstall.ps1") $publishOut -Force

    $installerDir = Split-Path -Parent $OutputInstallerPath
    if (-not (Test-Path $installerDir)) {
        New-Item -ItemType Directory -Force -Path $installerDir | Out-Null
    }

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
TargetName=$OutputInstallerPath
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
        throw "iexpress failed with code $($proc.ExitCode)"
    }

    Invoke-SignFile -FilePath $OutputInstallerPath
    Write-Host "Built self-contained installer: $OutputInstallerPath" -ForegroundColor Green
}
finally {
    if (Test-Path $publishOut) {
        Remove-Item -Path $publishOut -Recurse -Force -ErrorAction SilentlyContinue
    }
    if (Test-Path $sedPath) {
        Remove-Item -Path $sedPath -Force -ErrorAction SilentlyContinue
    }
}
