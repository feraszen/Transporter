[CmdletBinding()]
param([string]$ExpectedTag = '')
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location (Split-Path $PSScriptRoot -Parent)

[xml]$project = Get-Content -LiteralPath 'src/Transporter.csproj'
$version = [string]$project.Project.PropertyGroup.Version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Project version must be major.minor.patch.' }
if ($ExpectedTag -and $ExpectedTag -cne "v$version") { throw "Tag $ExpectedTag does not match project version v$version." }

dotnet run --project tests/updates/Transporter.UpdateTests.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw 'Update checks failed.' }
dotnet run --project tests/Transporter.NativeTests.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw 'Windows native copy checks failed.' }

dotnet publish src/Transporter.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o release/win-x64
if ($LASTEXITCODE -ne 0) { throw 'Application publish failed.' }
New-Item -ItemType Directory -Force artifacts | Out-Null
$compiler = Get-Command makensis.exe -ErrorAction SilentlyContinue
$nsis = if ($compiler) { $compiler.Source } else { Join-Path ${env:ProgramFiles(x86)} 'NSIS\makensis.exe' }
if (-not (Test-Path -LiteralPath $nsis)) { throw 'Install NSIS 3 Unicode before building Setup.' }
if (-not (Test-Path -LiteralPath 'release/win-x64/Transporter.exe')) { throw 'Published application is missing.' }
# Compile from the script folder explicitly; NSIS versions differ in how they
# infer the working directory when given a path with forward slashes.
Push-Location installer
try {
    & $nsis "/DAPP_VERSION=$version" 'Transporter.nsi'
    if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
} finally {
    Pop-Location
}

$setup = Join-Path 'artifacts' "Transporter-$version-Setup.exe"
$digest = (Get-FileHash -Algorithm SHA256 -LiteralPath $setup).Hash.ToLowerInvariant()
Set-Content -LiteralPath "$setup.sha256" -Encoding ascii -Value "$digest  $(Split-Path $setup -Leaf)"
git archive --format=zip "--output=artifacts/Transporter-$version-Source.zip" HEAD
if ($LASTEXITCODE -ne 0) { throw 'Source archive failed.' }
@"
Transporter $version (experimental)

- Windows 11 x64, English interface and 3D icon.
- Check for updates uses feraszen/Transporter GitHub Releases only, when clicked.
- Download and installation remain your choice. No silent executable replacement.
- USB transfer preserves source files; imports use a new batch folder.
- iPhone import is limited to USB-exposed photos/videos; iPhone upload is not supported.

Windows native file-copy tests and update-response tests passed for this build.
Physical phone transfers, UI display and Setup execution still require real-device testing.
The installer is unsigned and has not received an independent security audit or malware scan.
Keep Windows Security enabled and test with nonessential files first.

Install: close Transporter, download Setup and follow the wizard.
The Source ZIP and SHA-256 checksum are attached. A checksum does not authenticate a publisher.
"@ | Set-Content -LiteralPath artifacts/RELEASE-NOTES.md -Encoding utf8
Write-Host "Built Transporter $version in artifacts/"
