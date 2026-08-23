# Production distribution and data safety

## Identity, signing, and data

The permanent package ID is `rs.izracunajme.app`; the visible name is **Izračunaj me**. Android accepts an in-place update only when the package ID is identical, the production signing identity is compatible, and the version code is newer. The updater cannot bypass these checks.

`ApplicationDisplayVersion` is user-facing; `ApplicationVersion` is the authoritative Android version code. The current app stays at 1.0.1/versionCode 2. Versions are incremented manually. Signing values come from external CLI/environment values or ignored `Signing.local.props`; never commit a keystore, passwords, tokens, or credentials.

A normal package replacement preserves the private SQLite database. The updater never uninstalls the app, clears app data, changes the database path, deletes the database, or resets migrations. Backup/restore remains independent.

## Production beta updater

The stable public manifest URL is:

`https://raw.githubusercontent.com/aleksdev00/dcformacalc/main/update-manifest.json`

It is configured once in `MauiProgram`; ViewModels do not consume GitHub API JSON. The app performs one non-blocking check per process session after resources and Shell initialization. Offline or invalid automatic checks are ignored. Selecting **Kasnije** therefore suppresses further automatic prompts that session. Settings keeps an independent **Proveri ažuriranja** action and reports manual network failures.

Only `latest.versionCode > installed.versionCode` means an update exists. `version` is display text, and `releaseNotes` is rendered as plain text.

The public HTTPS APK is streamed to private `FileSystem.CacheDirectory/updates`, limited to 250 MB, and written as `.partial`. Failed/cancelled partials are deleted. Basic APK/ZIP validity is checked. If `sha256` exists, it must be 64 hexadecimal characters and match before installation; mismatch deletes the download and never invokes the installer.

Android installation uses a non-exported AndroidX `FileProvider` with a temporary read-only `content://` grant. Only `cache/updates/` is exposed. Direct APK installation requires `android.permission.REQUEST_INSTALL_PACKAGES`; `android.permission.INTERNET` is also present. On Android 8+, the app checks app-specific unknown-source access, explains it in Serbian, and offers **Otvori podešavanja**. It does not loop, force navigation, or install silently. No storage, camera, location, contacts, or microphone permission is requested.

## Manual GitHub release

1. Increment `ApplicationDisplayVersion` and `ApplicationVersion` manually.
2. Build a production Release `android-arm64` APK with the existing external signing configuration.
3. Verify it with `apksigner verify --verbose --print-certs <apk>` and confirm package/version/signing identity.
4. Run `scripts/prepare-release.ps1 -ApkPath <signed-apk> -ReleaseNotes '<plain Serbian text>'` to calculate SHA-256 and print a manifest template.
5. Create a public GitHub Release tagged, for example, `v1.0.2`.
6. Upload the asset as `rs.izracunajme.app-Signed.apk`.
7. Update `update-manifest.json`: `version`, `versionCode`, `apkUrl`, plain-text `releaseNotes`, `sha256`, and optional metadata.
8. Commit/push the manifest after the release asset is publicly downloadable.

The helper reads versions, validates the file, runs `apksigner` when available, computes SHA-256, and prints JSON. It never increments versions, publishes a release, stores credentials, or edits signing configuration.

## Honor 90 / Android 15 checklist

1. Keep production-signed 1.0.1/versionCode 2 installed with representative SQLite data.
2. Publish production-signed 1.0.2/versionCode 3 and update the manifest/hash.
3. Open 1.0.1 and confirm the automatic update prompt.
4. Tap **Kasnije** and confirm it does not repeat in the same session.
5. Open **Podešavanja → Proveri ažuriranja**.
6. Tap **Ažuriraj**.
7. Grant app-specific unknown-source access if Android requests it, return, and retry the update action.
8. Confirm the APK downloads and the Android installer opens.
9. Explicitly confirm Install.
10. Open the app and verify version 1.0.2.
11. Verify all prior projects, materials, elements, parts, and edge assignments remain.
12. Verify backup still works.
13. Disable networking and verify all application workflows still work.
