# Transporter 0.5.0

USB file transfer for Windows 11 x64, with an English interface and a green-and-blue 3D icon inspired by the supplied artwork. No account or companion phone app is required. USB file transfers work offline; the optional Check for updates button contacts GitHub only when clicked. This is an experimental release; real-device compatibility has not been validated in the build environment.

## Install and open

Close any running version of Transporter. Run `Transporter-0.5.0-Setup.exe` and follow the English setup wizard. Setup installs the app for your account in `%LOCALAPPDATA%\Programs\Transporter` and creates desktop and Start menu shortcuts with the new icon. No administrator access or internet connection is required for installation.

You can delete the downloaded setup file afterward. Keep the installed application folder in place. Uninstall through Windows Settings > Apps > Installed apps > Transporter.

## Connect your phone

Use a USB data cable and unlock the phone. The phone must appear under This PC in Windows Explorer before Transporter can browse it.

- Android: select **File transfer / MTP** in the USB notification. USB debugging and developer mode are not required.
- iPhone: allow photo access or trust the computer when prompted. Only locally available photos and videos exposed through USB are supported. Sending files to iPhone and browsing its general documents are not supported without changing the no-companion-app requirement.

Windows may require the manufacturer's device driver. An iPhone may need Apple's official device driver package. The app itself has no login screen.

## Copy files together

1. Click **Refresh devices**, select the phone and double-click its folders.
2. Check the files or folders you want, or click **Select all** to check the current folder's contents. Checked items take priority over highlighted rows. Folder selection includes its contents. Navigating to another folder clears the previous selection.
3. Click **Copy to PC**, choose a local destination and confirm the new batch folder. The default confirmation choice is No. Originals stay on the phone.
4. For Android uploads, explicitly select **Android - two-way transfer**, open a writable folder such as Download and click **Send to this folder**. Select multiple files with Ctrl or Shift and confirm the destination.
5. Follow the Windows progress dialog. Keep the cable connected until the operation finishes, then verify the destination files before deleting any originals yourself.

Windows-owned progress, device names and file dialogs may follow your Windows display language. Transporter's own labels, prompts, error context and setup wizard are in English. User filenames are not translated.

## File protection

Each imported batch gets a new folder. Windows is instructed to keep an additional copy under a different name when names collide. The app does not delete or move source files, execute copied files, install phone software, or disable operating-system protection. Canceling or disconnecting can leave partial copies; it does not roll back files already copied.

Local network paths, relative paths, special device paths, alternate data streams and local paths containing symbolic links/reparse points are rejected. For cloud placeholders, download a full local copy into an ordinary local folder first. A separate cloud-sync app may sync any destination you choose; use an unsynced local folder if you do not want that.

Keep Windows Security enabled and scan untrusted files before opening them. Transporter is not an antivirus product. Read `SECURITY.md` in the installation folder for the scope and limits of the review.

## Build and validation

Use .NET 10 SDK and `build-windows.cmd` to publish the self-contained Windows x64 application. Use NSIS 3 Unicode and `scripts/Build-Release.ps1` on Windows to run both test suites and build Setup. The release version comes from `src/Transporter.csproj`. Native integration tests are in `tests`; run `test-windows.cmd` on Windows with the SDK installed.

The application and installer can be built on Linux, but Windows UI, shortcut creation, native copy behavior and phone transfers need Windows and physical devices to validate. This release is not digitally signed and has not undergone an independent security audit or malware scan. Start with nonessential test files and retain backups.

## Updates from GitHub

Click **Check for updates** to query the latest published release of `feraszen/Transporter`. If a newer version exists, you can open its official GitHub page, download Setup and install it yourself after closing the app. Checks are never automatic; no executable is silently downloaded or replaced. The application uses no update source outside this GitHub repository.
