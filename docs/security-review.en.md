# Transporter 0.5.0: file protection review

This document describes a source review and build checks performed in a Linux environment. It is not a security certification, independent audit or guarantee that the application is free of vulnerabilities. Windows behavior and real phone transfers have not been tested here.

## Controls in the source

- The application and installer request ordinary user privileges. They install no services, drivers or startup tasks, and do not disable computer or phone protection.
- USB file transfer uses no network service, account login or analytics. The optional update button is a network client: only after a click, it requests the official GitHub Releases API over HTTPS, sending the application version in its User-Agent. It sends no filenames or phone details. Checks have a 15-second timeout, bounded response buffering and disabled automatic redirects. No credentials are supplied. Windows services or a separate cloud-sync application may still sync a selected folder; choose an unsynced local folder if needed.
- Transfer code invokes CopyItem, not source deletion, move or formatting operations. Delete/Move declarations in the native COM interface preserve its vtable layout and are not called by the transfer path.
- Phones start read-only. Android writing requires explicit mode selection. Recognized Apple/iPhone/iPad/iPod names additionally lock writing; this is a conservative name check rather than verified device identity.
- Each batch requires destination confirmation, defaulting to declining. Imports use a new batch folder. FOF_RENAMEONCOLLISION requests an additional named copy instead of replacement. Device-specific collision behavior still needs real-device tests.
- Local paths are checked for network/device syntax, relative paths, alternate data streams, mapped network drives and reparse points along the selected path.
- Native imports are restricted to System32. Phone objects retain their native Windows Shell identities rather than treating phone display paths as filesystem paths.
- Copied files are not executed or opened automatically. The Explorer button opens the current folder, not a selected file.
- The destination cannot be changed during a transfer. Cancellation may leave partial copies, but the app does not automatically remove originals or roll back destination files.
- Setup uses a fixed per-user folder. Uninstall checks the expected installation location and deletes named application files, not arbitrary user folders recursively.
- The new PNG and multi-resolution ICO are embedded resources. The installed shortcut uses an icon stored alongside the installed app, not a file in Downloads.

## Remaining limits

The executable and installer are unsigned. No independent malware scan or security audit was performed. A SHA-256 checksum can compare file integrity; it does not prove publisher identity or safety.

Update tests simulate GitHub responses, covering newer/equal/older versions, missing releases, rate limits, redirects, invalid version tags and rejection of draft/prerelease metadata. Release metadata cannot override the official browser URL.

Windows integration tests cover exact selections, Unicode names, recursive folders, source preservation, destination collisions, preflight failures and rejected path forms. They can be compiled in this environment but must be run on Windows. No phone compatibility result is implied by compilation.

Path checks do not sandbox the app against malware already running as the same user or guarantee prevention of concurrent filesystem changes. The app relies on Windows Shell, device drivers, .NET and NSIS. Files received from a phone may themselves contain malware. Keep Windows Security enabled, scan untrusted files before opening them, test small copies and retain backups.
