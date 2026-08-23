# Production distribution and data safety

## Android identity and upgrade compatibility

The permanent Android package ID is `rs.izracunajme.app`; the visible name is **Izračunaj me**. Android treats the former development ID, `com.companyname.furniturecuttingassistant`, as a different app. Before installing this build, uninstall old development/test installations that use the former ID. This change is intentionally before production data exists, so no cross-package data migration is provided.

Android accepts an update over an installed app only when the package ID is identical, the signing identity is compatible, and the version code is newer where Android requires it. The app does not and cannot bypass Android signature validation.

## Release versioning

- Patch (`1.0.1`): bug fixes and small improvements.
- Minor (`1.1.0`): new backwards-compatible functionality.
- Major (`2.0.0`): breaking or product-level changes.

`ApplicationDisplayVersion` is the semantic version shown to users. `ApplicationVersion` is the Android version code. Every distributed Android release must manually increment the version code monotonically; ordinary builds never increment either value automatically. The current release remains semantic version `1.0.0`, version code `1`.

Database migrations remain forward-only. Neither a normal build nor an application update changes the database location or clears app data.

## Permanent production signing

Create the permanent key manually and keep it outside this repository. Example only (replace every placeholder and do not paste real values into Git):

```text
keytool -genkeypair -v -keystore <secure-path>/<production-name>.jks -alias <permanent-alias> -keyalg RSA -keysize 2048 -validity 10000
```

Back up the keystore and its recovery information securely in more than one controlled location. Losing the signing identity can prevent normal future updates outside managed Play signing. Passwords and aliases must not enter Git, and every future APK for this package must use the same compatible signing identity.

Copy `src/FurnitureCuttingAssistant/Signing.local.props.example` to `Signing.local.props`, replace placeholders locally, and build Release. The local file, `*.jks`, and `*.keystore` are ignored. Alternatively pass the standard properties externally:

```powershell
dotnet publish src/FurnitureCuttingAssistant/FurnitureCuttingAssistant.csproj -c Release -f net10.0-android `
  -p:AndroidKeyStore=true `
  -p:AndroidSigningKeyStore=<path> `
  -p:AndroidSigningKeyAlias=<alias> `
  -p:AndroidSigningKeyPass=<key-password> `
  -p:AndroidSigningStorePass=<store-password>
```

Debug builds retain normal Android debug signing because signing properties are only supplied for Release.

## Local backup format and restore safety

Backup format version `1` is a ZIP named `IzracunajMe_Backup_YYYY-MM-DD_HH-mm_<suffix>.zip` containing:

```text
metadata.json
database/furniture_cutting.db3
```

Metadata stores the backup format version, app semantic version, UTC creation time, and database migration version as separate concepts. SQLite `VACUUM INTO` creates a transactionally consistent database snapshot that includes committed WAL data. Cache files, PDFs, WAL/SHM sidecars, and secrets are excluded. The ZIP is created in app cache and handed to the native Share Sheet; no broad storage permission is needed.

Restore first extracts to cache and verifies the ZIP, metadata, format, required database entry, SQLite integrity, required tables, migration compatibility, and metadata/schema agreement. Only after validation and explicit destructive confirmation is the live connection closed. The current database is moved aside, stale WAL/SHM files are removed, the validated database is installed, migrations are run, and the app data state is reinitialized. If replacement or reinitialization fails, the previous database is restored.

## Beta update checks

Update checks are manual-only and use the public stable manifest at `update-manifest.json`, currently fetched from the repository's public raw URL. Before each beta release, publish the APK as a public GitHub Release asset and update `version`, `versionCode`, `apkUrl`, and concise `releaseNotes` in the manifest. If the repository becomes private, host this non-secret manifest at another public static HTTPS endpoint and change only the update-source registration. Never embed a GitHub token in the APK.

When a newer semantic version **and** version code are present, Settings offers a non-forced update. Choosing **Ažuriraj** opens the public APK URL in the system browser; Android/download tooling handles download and installation confirmation. The only added permission is `android.permission.INTERNET`. There is no `ACCESS_NETWORK_STATE` or `REQUEST_INSTALL_PACKAGES`, and all core workflows remain offline.

## Honor 90 manual checklist

- Uninstall the old `com.companyname.furniturecuttingassistant` development app, then install `rs.izracunajme.app`.
- Open **Podešavanja** and verify the displayed version.
- Create a project, project material, element, parts, and edge-band assignments.
- Make a backup and save/share the ZIP to a location that can be selected again.
- Modify or delete the current data.
- Restore the backup, accept the replacement warning, and verify all original data.
- Close/reopen the app and verify persistence.
- Check updates with internet disabled and verify the controlled failure message.
- Check updates with internet enabled; verify current/latest behavior and that an available update opens through Android-native browser/download handling.
- With internet disabled, verify Projects, Materials, Elements, Parts, Edge Banding, final list, PDF export, and the calculation helper still work.
