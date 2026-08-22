# Furniture Cutting Assistant — Data Model

**Document:** `07\_DATA\_MODEL.md`  
**Version:** 1.0  
**Status:** V1 Persistence Model  
**Database:** SQLite  
**Primary Principle:** Stable local storage without coupling business logic to persistence


## 1. Purpose

This document defines the V1 persistence model for Furniture Cutting Assistant.

The database must reliably store:

- projects;

- furniture elements;

- parts;

- materials;

- project-material relationships;

- edge bands;

- edge-band assignments;

- basic application settings.

The persistence layer must remain an implementation detail.

Domain logic must not depend directly on SQLite.


## 2. Storage Technology

V1 uses:

**SQLite**

Reasons:

- fully local;

- offline;

- zero infrastructure cost;

- mature .NET support;

- appropriate for one-device V1 usage;

- supports transactions and indexes;

- easy future migration path.


## 3. ID Strategy

Primary entities should use:

```
`GUID / UUID`
```

represented in SQLite as text.

Recommended:

```
`TEXT PRIMARY KEY`
```

Example:

```
`"f47ac10b-58cc-4372-a567-0e02b2c3d479"`
```

This avoids dependence on sequential local database IDs and is friendlier to future import/export or synchronization.


## 4. Timestamp Strategy

Store timestamps in UTC.

Recommended format:

```
`ISO-8601 string`
```

Example:

```
`2026-08-21T18:25:43.000Z`
```

Fields commonly used:

```
`created\_at`

`updated\_at`
```

The UI converts timestamps to local time.


## 5. Database Versioning

The application must maintain a schema version.

Recommended approach:

```
`schema\_migrations`
```

Table:

```
`CREATE TABLE schema\_migrations (`

`    version INTEGER PRIMARY KEY,`

`    applied\_at TEXT NOT NULL`

`);`
```

Every schema change after V1 must be performed through a migration.

Do not delete and recreate the database during upgrades.


# Core Tables

## 6. projects

Stores furniture projects.

```
`CREATE TABLE projects (`

`    id TEXT PRIMARY KEY NOT NULL,`

`    name TEXT NOT NULL,`

`    note TEXT NULL,`


`    created\_at TEXT NOT NULL,`

`    updated\_at TEXT NOT NULL`

`);`
```

### Rules

- `name` is required.

- empty or whitespace-only names must be rejected at domain/service level.

- deleting a Project cascades to its Elements and Parts.

Recommended index:

```
`CREATE INDEX idx\_projects\_updated\_at`

`ON projects(updated\_at DESC);`
```

This supports recent-project sorting.


## 7. furniture\_elements

Stores generic elements inside Projects.

```
`CREATE TABLE furniture\_elements (`

`    id TEXT PRIMARY KEY NOT NULL,`

`    project\_id TEXT NOT NULL,`


`    name TEXT NOT NULL,`


`    width\_mm NUMERIC NULL,`

`    height\_mm NUMERIC NULL,`

`    depth\_mm NUMERIC NULL,`


`    note TEXT NULL,`


`    created\_at TEXT NOT NULL,`

`    updated\_at TEXT NOT NULL,`


`    FOREIGN KEY(project\_id)`

`        REFERENCES projects(id)`

`        ON DELETE CASCADE`

`);`
```

### Rules

- each Element belongs to exactly one Project;

- element dimensions may initially be nullable during editing;

- invalid dimensions must not be accepted as finalized data;

- no furniture-category field is required.

Recommended index:

```
`CREATE INDEX idx\_furniture\_elements\_project\_id`

`ON furniture\_elements(project\_id);`
```


## 8. materials

Stores reusable sheet/panel materials.

```
`CREATE TABLE materials (`

`    id TEXT PRIMARY KEY NOT NULL,`


`    name TEXT NOT NULL,`

`    code TEXT NULL,`


`    type TEXT NOT NULL,`

`    thickness\_mm NUMERIC NOT NULL,`


`    manufacturer TEXT NULL,`

`    supplier TEXT NULL,`


`    is\_custom INTEGER NOT NULL DEFAULT 0,`

`    is\_active INTEGER NOT NULL DEFAULT 1,`


`    created\_at TEXT NOT NULL,`

`    updated\_at TEXT NOT NULL`

`);`
```

SQLite boolean representation:

```
`0 = false`

`1 = true`
```

### Material type values

Suggested persisted values:

```
`chipboard`

`worktop`

`hdf\_hardboard`

`mdf`

`other`
```

Do not persist localized Serbian display names as business identifiers.

Recommended indexes:

```
`CREATE INDEX idx\_materials\_type`

`ON materials(type);`


`CREATE INDEX idx\_materials\_active`

`ON materials(is\_active);`
```

Optional search index:

```
`CREATE INDEX idx\_materials\_code`

`ON materials(code);`
```


## 9. project\_materials

Associates reusable Materials with Projects.

```
`CREATE TABLE project\_materials (`

`    project\_id TEXT NOT NULL,`

`    material\_id TEXT NOT NULL,`


`    alias TEXT NULL,`

`    sort\_order INTEGER NOT NULL DEFAULT 0,`


`    PRIMARY KEY(project\_id, material\_id),`


`    FOREIGN KEY(project\_id)`

`        REFERENCES projects(id)`

`        ON DELETE CASCADE,`


`    FOREIGN KEY(material\_id)`

`        REFERENCES materials(id)`

`        ON DELETE RESTRICT`

`);`
```

### Rules

- duplicate material assignment to the same Project is not allowed;

- deleting a Project removes relationship rows;

- deleting a referenced Material is restricted.

Recommended index:

```
`CREATE INDEX idx\_project\_materials\_material\_id`

`ON project\_materials(material\_id);`
```


## 10. parts

Stores individual physical parts.

```
`CREATE TABLE parts (`

`    id TEXT PRIMARY KEY NOT NULL,`

`    furniture\_element\_id TEXT NOT NULL,`


`    name TEXT NOT NULL,`

`    quantity INTEGER NOT NULL,`


`    length\_mm NUMERIC NOT NULL,`

`    width\_mm NUMERIC NOT NULL,`


`    material\_id TEXT NOT NULL,`


`    note TEXT NULL,`


`    value\_origin TEXT NOT NULL DEFAULT 'manual',`

`    is\_manually\_modified INTEGER NOT NULL DEFAULT 0,`


`    created\_at TEXT NOT NULL,`

`    updated\_at TEXT NOT NULL,`


`    FOREIGN KEY(furniture\_element\_id)`

`        REFERENCES furniture\_elements(id)`

`        ON DELETE CASCADE,`


`    FOREIGN KEY(material\_id)`

`        REFERENCES materials(id)`

`        ON DELETE RESTRICT`

`);`
```

### Valid `value\_origin`

Suggested values:

```
`manual`

`calculated`

`template`

`imported`
```

V1 may mostly create:

```
`manual`
```

but the field exists for future compatibility.

Recommended indexes:

```
`CREATE INDEX idx\_parts\_element\_id`

`ON parts(furniture\_element\_id);`


`CREATE INDEX idx\_parts\_material\_id`

`ON parts(material\_id);`
```


# Edge Band Tables

## 11. edge\_bands

Stores reusable edge-band catalog entries.

```
`CREATE TABLE edge\_bands (`

`    id TEXT PRIMARY KEY NOT NULL,`


`    name TEXT NOT NULL,`

`    code TEXT NULL,`


`    type TEXT NOT NULL,`

`    thickness\_mm NUMERIC NOT NULL,`


`    manufacturer TEXT NULL,`

`    supplier TEXT NULL,`


`    is\_custom INTEGER NOT NULL DEFAULT 0,`

`    is\_active INTEGER NOT NULL DEFAULT 1,`


`    created\_at TEXT NOT NULL,`

`    updated\_at TEXT NOT NULL`

`);`
```

Suggested persisted type values:

```
`abs`

`pvc`

`melamine`

`veneer`

`other`
```

Recommended indexes:

```
`CREATE INDEX idx\_edge\_bands\_type`

`ON edge\_bands(type);`


`CREATE INDEX idx\_edge\_bands\_active`

`ON edge\_bands(is\_active);`


`CREATE INDEX idx\_edge\_bands\_code`

`ON edge\_bands(code);`
```


## 12. edge\_band\_assignments

Stores edge banding for individual Part edges.

```
`CREATE TABLE edge\_band\_assignments (`

`    id TEXT PRIMARY KEY NOT NULL,`


`    part\_id TEXT NOT NULL,`

`    side TEXT NOT NULL,`

`    edge\_band\_id TEXT NOT NULL,`


`    created\_at TEXT NOT NULL,`

`    updated\_at TEXT NOT NULL,`


`    FOREIGN KEY(part\_id)`

`        REFERENCES parts(id)`

`        ON DELETE CASCADE,`


`    FOREIGN KEY(edge\_band\_id)`

`        REFERENCES edge\_bands(id)`

`        ON DELETE RESTRICT,`


`    UNIQUE(part\_id, side)`

`);`
```

### Valid `side` values

Persist canonical values:

```
`top`

`right`

`bottom`

`left`
```

Do not persist Serbian UI labels.

Recommended indexes:

```
`CREATE INDEX idx\_edge\_assignments\_part\_id`

`ON edge\_band\_assignments(part\_id);`


`CREATE INDEX idx\_edge\_assignments\_edge\_band\_id`

`ON edge\_band\_assignments(edge\_band\_id);`
```


# Optional/Future-Safe Tables

## 13. app\_settings

V1 may use a small key-value settings table.

```
`CREATE TABLE app\_settings (`

`    key TEXT PRIMARY KEY NOT NULL,`

`    value TEXT NULL`

`);`
```

Potential settings:

```
`default\_chipboard\_thickness\_mm`

`measurement\_unit`

`catalog\_seed\_version`
```

Do not move core project data into generic key-value storage.


## 14. templates

Templates are not required for V1.

If implemented later, they should use dedicated tables rather than overloading Projects.

Conceptually:

```
`templates`

`template\_parts`

`template\_calculation\_rules`
```

These are intentionally not defined in the V1 schema.


# Data Relationships

## 15. Relationship Overview

```
`projects`

`    │`

`    ├── project\_materials ───────── materials`

`    │`

`    └── furniture\_elements`

`              │`

`              └── parts ────────── materials`

`                    │`

`                    └── edge\_band\_assignments ─── edge\_bands`
```


## 16. Ownership Rules

Owned by Project:

```
`FurnitureElement`

`Part`

`EdgeBandAssignment`

`ProjectMaterial relationship`
```

Reusable catalog entities:

```
`Material`

`EdgeBand`
```

Therefore:

- Project deletion cascades through project-owned data;

- catalog entries survive Project deletion;

- referenced catalog entries cannot be hard-deleted.


# Delete Behavior

## 17. Delete Project

Deleting a Project should automatically delete:

```
`Furniture Elements`

`Parts`

`EdgeBandAssignments`

`ProjectMaterial relationships`
```

It must NOT delete:

```
`Materials`

`EdgeBands`
```


## 18. Delete Furniture Element

Deleting an Element automatically deletes:

```
`Parts`

`EdgeBandAssignments belonging to those Parts`
```


## 19. Delete Part

Deleting a Part automatically deletes:

```
`EdgeBandAssignments`
```

No dangling assignments may remain.


## 20. Delete Material

Hard deletion is prohibited while any of these reference it:

```
`project\_materials`

`parts`
```

Preferred normal behavior:

```
`is\_active = 0`
```


## 21. Delete EdgeBand

Hard deletion is prohibited while referenced by:

```
`edge\_band\_assignments`
```

Preferred behavior:

```
`is\_active = 0`
```


# Data Validation

## 22. Database Constraints vs Domain Validation

SQLite constraints provide a final safety layer.

User-friendly validation belongs in:

```
`domain / application services`
```

Do not rely only on SQLite exceptions to validate user input.


## 23. Numeric Validation

The application must reject:

```
`quantity \<= 0`

`length\_mm \<= 0`

`width\_mm \<= 0`

`material thickness \<= 0`
```

For unfinished Element forms, Width/Height/Depth may temporarily remain null until submission/autosave validation rules determine otherwise.


## 24. Database CHECK Constraints

Where SQLite support and migration simplicity permit, add CHECK constraints.

Example:

```
`quantity INTEGER NOT NULL CHECK(quantity \> 0)`
```

and:

```
`length\_mm NUMERIC NOT NULL CHECK(length\_mm \> 0),`

`width\_mm NUMERIC NOT NULL CHECK(width\_mm \> 0)`
```

Material:

```
`thickness\_mm NUMERIC NOT NULL CHECK(thickness\_mm \> 0)`
```

EdgeBand thickness may use:

```
`CHECK(thickness\_mm \>= 0)`
```

if a zero-value custom band is intentionally allowed.

Prefer `\> 0` unless a validated use case requires otherwise.


# Search and Sorting

## 25. Project Ordering

Home screen should normally query Projects by:

```
`updated\_at DESC`
```

Most recently used Projects appear first.


## 26. Element Ordering

V1 should preserve a stable element order.

Options:

- created order;

- explicit `sort\_order`.

To avoid a future migration if manual reordering is likely, consider adding:

```
`sort\_order INTEGER NOT NULL DEFAULT 0`
```

to `furniture\_elements`.

Recommended final V1 definition should include it.


## 27. Part Ordering

Part order matters for readability.

Add:

```
`sort\_order INTEGER NOT NULL DEFAULT 0`
```

to `parts`.

This supports future drag-and-drop/manual ordering without schema redesign.

Therefore final `parts` definition should contain:

```
`sort\_order`
```


## 28. Final Recommended furniture\_elements Extension

Add:

```
`sort\_order INTEGER NOT NULL DEFAULT 0`
```

Resulting important fields:

```
`id`

`project\_id`

`name`

`width\_mm`

`height\_mm`

`depth\_mm`

`note`

`sort\_order`

`created\_at`

`updated\_at`
```


## 29. Final Recommended parts Extension

Add:

```
`sort\_order INTEGER NOT NULL DEFAULT 0`
```

This allows the UI to maintain intuitive Part order.


# Transaction Rules

## 30. Transactions

Multi-step destructive or cloning operations must use transactions.

Examples:

### Duplicate Part

Transaction should:

1. create new Part;

2. duplicate EdgeBandAssignments;

3. commit.

If assignment copying fails, the whole operation should roll back.


## 31. Duplicate Element

If future V1 convenience includes element duplication:

1. duplicate FurnitureElement;

2. duplicate Parts;

3. remap new Part IDs;

4. duplicate edge assignments;

5. commit transaction.

Never leave half-duplicated Elements.


## 32. Delete Project

Delete operation should be atomic.

SQLite foreign-key cascades handle ownership cleanup, but foreign keys must actually be enabled.


# SQLite Configuration

## 33. Foreign Keys

SQLite foreign-key enforcement must be enabled on every database connection.

Required:

```
`PRAGMA foreign\_keys = ON;`
```

Do not assume this is automatically enabled.


## 34. WAL Mode

Consider enabling:

```
`PRAGMA journal\_mode = WAL;`
```

for improved reliability/concurrency.

V1 is single-user/local, so this is optional but recommended if supported cleanly by the chosen SQLite library.


## 35. Busy Timeout

Configure a reasonable SQLite busy timeout if the selected library requires it.

Avoid transient save failures caused by short-lived database locks.


# Repository Boundaries

## 36. No Direct SQL From ViewModels

ViewModels MUST NOT execute SQL.

Prohibited:

```
`ViewModel`

`    ↓`

`SQLiteConnection.Query(...)`
```

Preferred:

```
`ViewModel`

`    ↓`

`Application Service`

`    ↓`

`Repository`

`    ↓`

`SQLite`
```


## 37. Repository Concepts

Recommended repositories:

```
`IProjectRepository`

`IFurnitureElementRepository`

`IPartRepository`

`IMaterialRepository`

`IEdgeBandRepository`
```

A dedicated repository for `EdgeBandAssignment` is optional.

Assignments may be handled through `IPartRepository` if that keeps transactional consistency cleaner.


## 38. Aggregate Loading

The application must avoid excessive repeated queries when opening a Project.

Possible service:

```
`ProjectService.GetProjectDetailsAsync(projectId)`
```

which loads:

- Project;

- Materials;

- Elements;

- Parts;

- EdgeAssignments.

Implementation may use multiple indexed queries rather than one giant SQL join.

Maintain readability over premature optimization.


# Material Catalog Seed Data

## 39. Seed Versioning

If the application ships with initial Material or EdgeBand data, store a seed version.

Example:

```
`catalog\_seed\_version = 1`
```

Seed logic must be idempotent.

Launching the application twice must not create duplicate catalog entries.


## 40. Seed IDs

Seeded catalog records should use stable predefined GUIDs.

Do not generate new IDs every time the seed process runs.

This enables safe future updates.


## 41. User-Created vs Seeded Data

Use:

```
`is\_custom`
```

to distinguish manually created records.

Example:

```
`seeded material:`

`is\_custom = 0`


`manual material:`

`is\_custom = 1`
```

This does not affect how a Part uses the Material.


## 42. Seed Updates

Future application updates may add new seed catalog entries.

They must NOT:

- overwrite custom user materials;

- delete referenced materials;

- reset catalog state;

- duplicate existing stable seed IDs.


# Data Backup Future Compatibility

## 43. Export Compatibility

Although backup/export is outside required V1 scope, the schema should make future serialization straightforward.

GUID-based identities and explicit relationships support future export to:

```
`JSON`

`ZIP backup`

`Cloud synchronization`
```

No implementation is required now.


# Migration Safety

## 44. Never Drop User Data Casually

Production migrations must not use:

```
`DROP TABLE projects;`
```

followed by recreation unless data has been safely migrated.

The application contains real work data.

Data preservation has higher priority than migration simplicity.


## 45. Migration Failure

If migration fails:

- application must not continue against a partially migrated schema;

- report a controlled error;

- preserve existing database where possible;

- log technical details locally for debugging.

Do not automatically delete the database as a recovery strategy.


# Suggested V1 Tables Summary

## 46. Required Tables

```
`schema\_migrations`

`projects`

`furniture\_elements`

`materials`

`project\_materials`

`parts`

`edge\_bands`

`edge\_band\_assignments`

`app\_settings`
```

`app\_settings` is simple enough to include from V1 even if only minimally used.


# Final Entity Mapping

## 47. Project

```
`projects`
```


## 48. FurnitureElement

```
`furniture\_elements`
```


## 49. Material

```
`materials`
```


## 50. ProjectMaterial

```
`project\_materials`
```


## 51. Part

```
`parts`
```


## 52. EdgeBand

```
`edge\_bands`
```


## 53. EdgeBandAssignment

```
`edge\_band\_assignments`
```


# Final V1 Schema Principles

## 54. Non-Negotiable Rules

1. Use stable GUID identities.

2. Enable SQLite foreign keys.

3. Project-owned records cascade on deletion.

4. Shared catalog records do not cascade with Projects.

5. Referenced Materials and EdgeBands cannot be hard-deleted.

6. Do not store the final parts list as duplicated data.

7. Do not encode furniture type in the schema.

8. Do not encode woodworking behavior through Part names.

9. Do not hardcode material thicknesses.

10. Use migrations from the beginning.

11. Do not let ViewModels access SQLite directly.

12. Multi-record operations must be transactional.

13. Seed data must be idempotent.

14. User-created catalog data must survive upgrades.

15. Database upgrades must prioritize data preservation.


## 55. Data Model Success Criterion

The V1 persistence model is successful when the application can be upgraded in the future to support templates, calculations, AI, export, and cloud synchronization without replacing the core Project → Element → Part schema.

