# Production hardening, data safety and UX safety

## Scope and failure model

Izračunaj me is primarily an offline Android workshop application. Its authoritative user data is a local SQLite database; document identity and units are ordinary local preferences. There is no authentication, user account, cloud synchronization, remote application database, or public API. Consequently, server-side authorization, tenant isolation, account takeover, API abuse, and cloud conflict resolution are not current attack surfaces. The updater is the only routine network surface.

The credible production risks are accidental permanent deletion, abandoning edited fields, rapid repeated commands, process termination or storage exhaustion during a write, SQLite transaction failure or corruption, malformed/malicious backup archives, failed restore, incompatible future schemas, malformed or interrupted updates, wrong APK/signing identity, Android lifecycle navigation, stale asynchronous loads, and huge/malformed input.

## Controls and decisions

- SQLite enables foreign keys on the production connection and verifies the pragma. Ownership relationships cascade (Project → Element → Part → edge assignment); catalog references from Parts/assignments are restricted. Multi-row Part saves and Part/Element duplication remain transactional.
- A database whose migration history is newer than this binary is rejected. It is never downgraded, reset, or automatically repaired. `PRAGMA quick_check` is available for controlled diagnostics; backup validation uses the stronger integrity check and verifies actual `foreign_key_check` rows.
- Editor navigation uses one Shell guard for toolbar, Shell/tab, and Android Back. Only authoritative editable values are fingerprinted; calculation preview and picker open/close state are excluded. Successful save accepts the new baseline. Critical saves/deletes/duplicates/restore remain non-navigable while busy.
- Existing ViewModel `IsBusy` guards and `finally` resets prevent rapid repeated mutations. Part create/update plus edge assignments and both duplication graphs remain repository transactions. Failed Save-and-next does not call the form reset path.
- Numeric parsing accepts trimmed decimal comma or dot and rejects empty, letters, repeated separators, zero, and negatives. Technical ceilings are 1,000,000 mm per dimension, 10,000 mm thickness, and quantity 1,000,000. These are overflow/layout safety limits, not furniture rules. Names are limited to 200 characters, notes to 10,000, codes to 100, and document display name to 120 where enforced.
- Backup format remains version 1. Archives must contain exactly the known metadata and database entries, at most 8 entries, with no rooted, empty-segment, dot-segment, backslash, traversal, duplicate critical, or unexpected paths. Metadata is limited to 64 KiB; database to 512 MiB; total uncompressed content to 512 MiB + 64 KiB. Extraction is streamed with a second byte counter. The live database is replaced only after validation, while the previous database is retained until reopen/migration succeeds and restored on failure.
- Backup creation uses SQLite `VACUUM INTO` for a committed snapshot (including WAL state), creates a `.partial` archive, and renames only after ZIP finalization. PDF, backup, and APK code surfaces controlled exceptions to users and remove their own partial files where safe.
- Update manifest and APK URLs use HTTPS. Update versions are monotonic by Android `versionCode`; normal updater never offers equal/older versions. APK downloads have a 250 MiB streamed limit, timeouts, partial cleanup, ZIP/APK signature bytes, and SHA-256 verification; installation remains Android's explicit package-installer flow. Android itself enforces matching package signing identity—no custom bypass exists.
- Android cleartext traffic and platform auto-backup are disabled. Only `INTERNET` and updater-required `REQUEST_INSTALL_PACKAGES` are declared. FileProvider is non-exported and exposes only `cache/updates/`, not database, backup, files, or the full cache root.
- Logging is local framework logging with debug provider only in Debug. No telemetry or remote crash reporting was added. Passwords, keystores, backup contents, SQL, and profile data must not be logged. Unexpected fatal exceptions are not swallowed globally.

## Coverage boundaries and remaining manual checks

Automated close/reopen tests are process-restart equivalents, not Android process-death simulation. Android picker return, gesture back, storage-full behavior, package installer signature rejection, and launch on a physical Honor 90 require device testing. SQLite connection replacement is guarded against concurrent initialization/replacement, while callers still receive the shared full-mutex connection; restore is UI-exclusive but a future background database worker should use an explicit database operation lease before being introduced.

No woodworking formula, dimension semantic, production formula, edge geometry, PDF layout, duplication semantic, or archive semantic is changed by this phase.
