# Publishing updates through GitHub

The application checks only `https://api.github.com/repos/feraszen/Transporter/releases/latest`. After confirmation, it opens only the fixed official page `https://github.com/feraszen/Transporter/releases/latest`. It does not execute release metadata or install executables automatically.

## Prepare a version

1. Update `<Version>` in `src/Transporter.csproj`, using `major.minor.patch`, and add a changelog entry. Setup gets its version from the build script.
2. Commit and push the source to `main`.
3. Wait for **Windows build and release** to pass in Actions. It runs update-response tests and native file-copy checks, publishes the app and compiles NSIS Setup.
4. Test the build artifact on Windows 11 and physical phones. Hosted tests exercise local Shell copying, not USB compatibility or installer UI.
5. Tag the reviewed commit and push it:

```sh
git tag v0.5.1
git push origin v0.5.1
```

The tag must match the project version; a mismatch stops the build.

## Published files

The tag workflow publishes Setup, its `.sha256` checksum and a source ZIP as GitHub Release assets. Build and PR jobs have read-only repository permission; only the release job receives content-write permission. Existing releases are left unchanged. Do not force-push release tags or replace published binaries; publish a new patch version instead.

Checksums compare integrity and do not authenticate a publisher. Trusted Authenticode signing needs a certificate and a separately configured signing process. Do not tell users to disable Windows protection.

## User update flow

Users click **Check for updates**, choose whether to open the GitHub page, download Setup, close Transporter and install it. Drafts and prereleases are not offered. USB transfer still works offline. Versions before 0.5.0 need one manual installation to gain the update button.

GitHub Actions must be enabled. Publishing uses the repository's automatic `GITHUB_TOKEN`; no personal token is stored in the source.
