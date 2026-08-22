# Furniture Cutting Assistant — Local Storage and Data Safety

**Document:** `10\_LOCAL\_STORAGE\_AND\_DATA\_SAFETY.md`  
**Version:** 1.0  
**Status:** V1 Persistence and Safety Specification  
**Platform:** .NET MAUI — Android-first  
**Database:** SQLite  
**Operation:** Offline-first


## 1. Purpose

This document defines how Furniture Cutting Assistant stores and protects user data locally.

The application is intended to contain real furniture-project information.

Loss or corruption of project data is therefore considered a critical failure.

The storage layer must prioritize:

1. data integrity;

2. predictable autosave;

3. safe migrations;

4. transactional writes;

5. recovery from interrupted operations;

6. minimal risk of silent data loss.


## 2. Storage Model

V1 stores application data locally using SQLite.

The database contains:

- Projects;

- Furniture Elements;

- Parts;

- Materials;

- Project Materials;

- Edge Bands;

- Edge Band Assignments;

- application settings;

- schema migration history.

The database is the authoritative persisted source of truth.


## 3. Database Location

The SQLite database must be stored inside the application's private data directory.

Use the platform-appropriate .NET MAUI application data path.

Conceptually:

```
`FileSystem.AppDataDirectory`
```

The database must not be stored in:

- Downloads;

- shared public storage;

- temporary cache directories;

- arbitrary user-accessible paths.


## 4. Database Filename

Use one stable database filename.

Example:

```
`furniture\_cutting.db3`
```

The filename must not include:

- current project name;

- date;

- app version.

Application upgrades should continue using the same database.


## 5. Database Initialization

On application startup:

```
`Application starts`

`    ↓`

`Resolve database path`

`    ↓`

`Open/create database`

`    ↓`

`Enable SQLite foreign keys`

`    ↓`

`Check migration state`

`    ↓`

`Apply pending migrations`

`    ↓`

`Run safe seed updates`

`    ↓`

`Application becomes ready`
```

The UI must not begin normal data operations before initialization succeeds.


## 6. Foreign Keys

Every database connection must enable:

```
`PRAGMA foreign\_keys = ON;`
```

This is mandatory.

Foreign-key behavior defined in the data-model document must not rely on SQLite defaults.


## 7. WAL Mode

If the chosen SQLite library supports it reliably, enable:

```
`PRAGMA journal\_mode = WAL;`
```

Advantages include:

- improved resilience;

- better write/read behavior;

- reduced locking issues.

If WAL introduces platform-specific instability, standard SQLite journaling is acceptable.

Reliability has priority.


## 8. Busy Timeout

Configure a reasonable busy timeout if supported.

Short-lived database locks should not immediately fail legitimate user operations.

Do not create aggressive retry loops.


# Autosave

## 9. Autosave Principle

The application should minimize the possibility that valid user work exists only in memory.

However, autosave must not write invalid half-completed fields directly into final domain records.

Use controlled persistence boundaries.


## 10. Recommended Save Boundaries

Typical save triggers include:

- creating a Project;

- leaving a valid Project-name field;

- creating/updating an Element;

- saving a Part editor;

- assigning Material;

- assigning/removing Edge Band;

- reordering items if supported;

- updating a Project note;

- leaving a valid editing screen.

The application does not need to write to SQLite after every individual keypress.


## 11. Edit Buffer

Forms may keep temporary ViewModel/edit-model state while the user is typing.

Example:

```
`Stored Part:`

`Length = 564`


`User types:`

`""`

`then`

`"5"`

`then`

`"56"`

`then`

`"560"`
```

The application should not persist the temporary invalid states:

```
`empty`

`5`

`56`
```

unless the field itself is already valid and autosave behavior intentionally supports it.


## 12. Valid Form Save

When a logical edit is valid:

```
`Validate`

`    ↓`

`Map edit model to domain state`

`    ↓`

`Persist transactionally`

`    ↓`

`Update UI state`
```

If persistence fails, the user must not be told the save succeeded.


## 13. Unsaved Valid Changes

If a screen contains valid unsaved changes and the user navigates away:

Preferred behavior:

```
`attempt save automatically`
```

If the save succeeds:

```
`navigate normally`
```

If it fails:

```
`stay on screen where practical`

`show clear error`
```

Do not silently discard valid data.


# Transactions

## 14. Transaction Principle

Any operation involving multiple dependent writes must use one transaction.

The user must never end up with half-completed domain operations.


## 15. Duplicate Part

Duplicating a Part requires:

1. create new Part;

2. copy Edge Band Assignments;

3. assign new IDs;

4. commit.

All steps must occur in one transaction.

If copying Edge Bands fails:

```
`rollback entire duplicate operation`
```


## 16. Duplicate Element

If implemented, duplication requires:

1. create Element;

2. duplicate all Parts;

3. remap Part IDs;

4. duplicate all Edge Band Assignments;

5. commit.

Never expose a partially duplicated Element.


## 17. Delete Project

Project deletion is one logical operation.

Use:

- SQLite foreign-key cascade;

- transaction where appropriate.

After commit, the deleted Project must no longer appear anywhere.


## 18. Material Removal

Removing a Material from a Project must verify dependencies first.

If Parts still use it:

```
`do not remove relationship silently`
```

The operation should fail with a user-friendly explanation or require reassignment first.


# Migration System

## 19. Migrations From Day One

V1 must use explicit database migrations.

Do not rely on:

```
`delete database and recreate schema`
```

during application upgrades.


## 20. Migration Table

Use:

```
`schema\_migrations`
```

with:

```
`version`

`applied\_at`
```

Each migration has one monotonically increasing version.

Example:

```
`001\_initial\_schema`

`002\_add\_part\_sort\_order`

`003\_add\_template\_support`
```


## 21. Migration Atomicity

Each migration should run inside a transaction whenever SQLite supports the required operations transactionally.

If a migration fails:

- roll it back;

- do not mark it applied;

- do not continue normal application startup.


## 22. Migration Failure Behavior

If database migration fails:

1. preserve the existing database;

2. log the technical error locally;

3. stop normal write operations;

4. show controlled error state.

Example UI:

```
`Aplikacija nije uspela da pripremi podatke.`


`Tvoji projekti nisu obrisani.`

`Pokušaj ponovo da pokreneš aplikaciju.`
```

Do not automatically delete or reset the database.


## 23. Forward-Only Migrations

Production schema evolution should generally use forward migrations.

V1 does not require downgrade migration support.

Application releases must not casually assume downgrade compatibility.


# Catalog Seed Data

## 24. Seed Data

The application may ship with initial:

- Material;

- Edge Band

catalog data.

Seed data exists only to speed up user input.


## 25. Idempotent Seeding

Running seed logic multiple times must not create duplicates.

Seed records must use stable IDs.

Example:

```
`K110SM seed material`

`→ always same predefined GUID`
```


## 26. Catalog Seed Version

Store a seed version in application settings.

Example:

```
`catalog\_seed\_version = 1`
```

Future app releases can add new entries safely.


## 27. Never Overwrite Custom Data

Seed updates must not:

- overwrite custom Material names;

- overwrite user-created Edge Bands;

- delete custom entries;

- reset active/inactive state without explicit migration logic.


## 28. Seeded Records Already Used

If a seeded Material is already referenced by Parts, future seed updates must preserve referential stability.

Do not replace its ID.


# Data Integrity

## 29. Stable IDs

Use GUIDs for domain identities.

This reduces collision risk and improves future:

- export;

- import;

- backup;

- synchronization.


## 30. Referential Integrity

The database must never intentionally contain:

- Part pointing to nonexistent Element;

- Part pointing to nonexistent Material;

- Edge assignment pointing to nonexistent Part;

- Edge assignment pointing to nonexistent Edge Band.

Use foreign keys plus application validation.


## 31. Final Parts List

The final parts list must never be persisted as an independent duplicated snapshot.

It is derived from:

```
`Project`

`→ Elements`

`→ Parts`

`→ Materials`

`→ Edge Assignments`
```

This prevents stale final-list data.


## 32. No Silent Repair

If inconsistent/corrupt data is detected, do not silently invent replacement values.

Example:

```
`Part references missing Material`
```

Do not automatically assign:

```
`White 18 mm`
```

Instead show a controlled repair state.


# App Lifecycle

## 33. App Backgrounding

Mobile applications may be paused at any moment.

The application must assume:

```
`user may leave app immediately after editing`
```

Therefore important logical edits should be persisted promptly.


## 34. App Termination

The application must remain safe if Android terminates the process after backgrounding.

Valid saved operations must already exist in SQLite.

Do not rely on:

```
`save everything only in OnSleep/OnClose`
```

as the main persistence strategy.


## 35. Crash During Write

SQLite transaction behavior should ensure multi-step operations either:

- commit completely;

- or roll back.

The application should not require manual recovery after normal interrupted writes.


# Deletion Safety

## 36. Project Delete Confirmation

Deleting a Project requires explicit confirmation because it removes:

- Elements;

- Parts;

- ProjectMaterial associations;

- Edge assignments.

Catalog Materials and EdgeBands survive.


## 37. Element Delete Confirmation

If an Element contains Parts, deletion requires confirmation.

Example:

```
`Obriši element?`


`Biće obrisano 7 delova iz ovog elementa.`
```


## 38. Part Delete

Part deletion may use:

- lightweight confirmation;

- or immediate deletion with short Undo action.

Choose the simplest reliable implementation matching the approved UI.

If Undo is implemented, ensure it restores:

- Part;

- Edge Band Assignments.


# Data Logging

## 39. Local Logging

Log technical storage failures locally.

Recommended categories:

```
`DatabaseInitialization`

`Migration`

`Repository`

`Transaction`

`Seed`

`UnexpectedPersistenceError`
```

Do not log all user project contents by default.


## 40. Sensitive Log Minimization

Avoid logging:

- full Project notes;

- full lists of customer/project names;

- unnecessary business data.

Technical logs should primarily include:

- operation name;

- entity IDs;

- exception details;

- migration version.


# Backup Strategy

## 41. V1 Backup Scope

Manual backup/export is not required for the first V1 release.

However, the architecture must not make it difficult to add later.


## 42. Future Backup Format

Future versions may export:

```
`Furniture Cutting Backup`

`    ├── metadata.json`

`    ├── projects.json`

`    ├── materials.json`

`    ├── edge\_bands.json`

`    └── optional assets`
```

Exact format is not part of V1.


## 43. Future Restore

Restore should eventually validate:

- schema version;

- IDs;

- references;

- duplicate records.

Do not implement now.


# Data Editing Safety

## 44. Manual Overrides

If a Part was calculated and then manually edited:

```
`IsManuallyModified = true`
```

This state must persist.

Restarting the app must not lose manual-override metadata.


## 45. Recalculation Safety

Future recalculation cannot silently replace manually modified values.

Persistence must preserve enough state to support this policy.


## 46. Material Inactivation

Inactive Material remains referenced safely by historical/current Parts.

Do not rewrite Parts to another Material when catalog entries are deactivated.


## 47. Edge Band Inactivation

Same rule applies to EdgeBands.

Existing assignments remain valid.


# Repository Behavior

## 48. Repository Return Values

Repositories should provide clear outcomes.

Avoid silent methods such as:

```
`Task SaveAsync(...)`
```

that swallow errors.

Persistence failures must propagate through controlled application-level handling.


## 49. Not Found

If an entity no longer exists:

```
`requested Project ID not found`
```

return a controlled not-found result rather than causing null-reference failures.


## 50. Cancellation

Async repository/service methods should support cancellation where practical for page lifecycle operations.

Do not overcomplicate short local database actions.


# Performance and Reliability

## 51. Do Not Load Entire Database

Opening one Project should not require loading every Project and every Part in the database.

Query only required data.


## 52. Avoid N+1 Where Obvious

When displaying a list of Parts, avoid performing separate Material/Edge queries for every card when a simple grouped query/service loading strategy can avoid it.

Do not prematurely build a complex ORM abstraction solely for this.


## 53. Batch Operations

Use transactions/batch operations for:

- seed insertion;

- duplication;

- migrations.


# Application Settings

## 54. Settings Persistence

Simple app settings may be stored in:

```
`app\_settings`
```

or platform preferences when appropriate.

Do not split important domain settings randomly between multiple persistence systems.


## 55. Database-Related Settings

Settings such as:

```
`schema version`

`seed version`
```

must use controlled internal storage and must not be exposed as editable user preferences.


# Installation and Upgrade

## 56. First Install

First launch:

```
`create DB`

`apply initial schema`

`seed catalog`

`show Projects screen`
```

No internet required.


## 57. App Upgrade

Upgrade:

```
`keep existing database`

`apply missing migrations`

`apply safe seed update`

`retain all user data`
```

The application update process must never intentionally reset Projects.


## 58. Uninstall

Standard Android uninstall may remove local app data.

V1 does not promise backup across uninstall/reinstall.

This limitation is acceptable for V1 but should be understood for future backup planning.


# Required Test Scenarios

## 59. Storage Tests

At minimum verify:

1. Create Project → restart → Project exists.

2. Create Element → restart → Element exists.

3. Create Part → restart → dimensions preserved.

4. Add Edge Bands → restart → assignments preserved.

5. Multiple Materials remain correctly associated.

6. Delete Project cascades owned data.

7. Delete Project does not delete Materials.

8. Referenced Material hard-delete is rejected.

9. Referenced EdgeBand hard-delete is rejected.

10. Duplicate Part copies edge assignments.

11. Failed duplicate transaction leaves no partial copy.

12. Seed process can run twice without duplicates.

13. Migration runs only once.

14. Foreign keys are enabled.

15. Invalid dangling references cannot normally be inserted.


# Non-Negotiable Rules

## 60. Data Safety Rules

1. Never reset the database as normal error recovery.

2. Never silently discard valid edits.

3. Never silently overwrite manual overrides.

4. Never hard-delete referenced catalog records.

5. Never duplicate the final parts list as persistent state.

6. Always use transactions for multi-record logical operations.

7. Use schema migrations from V1 onward.

8. Keep seed logic idempotent.

9. Preserve user-created catalog entries across updates.

10. Do not rely on application shutdown to save work.

11. Do not write invalid form state into valid persisted entities.

12. Do not require internet for storage operations.

13. Database failure must be visible to the application layer.

14. Existing Project data has priority over migration convenience.


## 61. Success Criterion

Local persistence is considered successful when the primary user can work normally, close the application at arbitrary points after completed actions, reopen it later, and trust that all valid Project, Material, Part, and Kantovanje data remains exactly as saved.

