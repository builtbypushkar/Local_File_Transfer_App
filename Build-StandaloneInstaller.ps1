# Run this script once with internet access to bundle the .NET 8 Windows Desktop & ASP.NET Core runtimes
# into a self-contained single-file LanShare-Setup.exe that works on ANY Windows 10/11 PC without installing .NET.
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $repoRoot "LanShareApp\LanShareApp.csproj"
$publishOut = Join-Path $PSScriptRoot "staging"

if (Test-Path $publishOut) {
    Remove-Item -Path $publishOut -Recurse -Force
}

dotnet publish $proj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $publishOut

Copy-Item (Join-Path $PSScriptRoot "Install.cmd") $publishOut -Force
Copy-Item (Join-Path $PSScriptRoot "Install.ps1") $publishOut -Force
Copy-Item (Join-Path $PSScriptRoot "Uninstall.ps1") $publishOut -Force

$htmlFile = Join-Path $publishOut "WebClient\mobile-ui.html"
if (Test-Path $htmlFile) {
    Copy-Item $htmlFile (Join-Path $publishOut "mobile-ui.html") -Force
}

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

Start-Process -FilePath "iexpress.exe" -ArgumentList "/N", "/Q", $sedPath -Wait
Write-Host "Built self-contained installer: $targetExe" -ForegroundColor Green
