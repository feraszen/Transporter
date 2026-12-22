# Transporter

<img src="src/assets/Transporter.png" width="100" alt="Transporter 3D icon">

An experimental Windows 11 x64 app for copying files over USB, with an English interface and no account requirement.

[Download the latest release](https://github.com/feraszen/Transporter/releases/latest) · [العربية](README.ar.md) · [Usage guide](README.en.md) · [Security and limitations](docs/security-review.en.md)

| Device | Phone to PC | PC to phone |
| --- | --- | --- |
| Android using File transfer / MTP | Shared files, photos, videos and folders | Writable shared-storage folders |
| iPhone | Locally available photos/videos exposed by USB | **Not supported** without changing the no-companion-app requirement |

Check multiple items or select all, then copy them as one batch. Originals are kept. Imports create a new destination folder, and Windows is instructed to keep an additional named copy when names collide. USB transfer works offline.

## Install and update

Download Setup from **this repository's Releases**, close any running version and follow the installer. Setup installs per-user and creates desktop and Start menu shortcuts without requesting administrator privileges.

Starting with 0.5.0, **Check for updates** queries this repository's latest published GitHub Release only when clicked. A newer version can be downloaded from the official GitHub page and installed by the user. There is no background service or silent executable replacement. Older versions need one manual installation of 0.5.0 or later to receive this button.

The installer is unsigned. This app is not an antivirus product or a backup system. Keep Windows Security enabled, retain backups and test nonessential files first. Windows copy tests do not establish physical-phone compatibility. See each release's validation notes.

## Build

Requirements: Windows x64, .NET 10 SDK, Git and NSIS 3 Unicode.

```powershell
./scripts/Build-Release.ps1
```

The script runs update-response tests and Windows Shell copy integration tests, publishes the self-contained app and creates Setup, its checksum and a source ZIP under `artifacts/`. The application-version source is `src/Transporter.csproj`.

For tests only, run `test-windows.cmd`. Update tests also work on Linux/macOS with .NET 10:

```sh
dotnet run --project tests/updates/Transporter.UpdateTests.csproj -c Release
```

See [release instructions](docs/RELEASING.md) to publish future updates. A matching version tag such as `v0.5.1` publishes a GitHub Release after Windows tests and packaging succeed. Binaries belong in Releases, not Git history.

No project-wide reuse license has been selected. The release build copies license notices from the exact .NET runtime it bundles; reference notices are in `installer/licenses/`.
