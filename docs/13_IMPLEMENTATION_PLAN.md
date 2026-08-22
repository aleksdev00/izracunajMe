# Furniture Cutting Assistant — Implementation Plan

**Document:** `13\_IMPLEMENTATION\_PLAN.md`  
**Version:** 1.0  
**Status:** V1 Implementation Roadmap  
**Framework:** .NET MAUI  
**Language:** C\#  
**Architecture:** MVVM  
**Persistence:** SQLite  
**Primary Target:** Android  
**UI Source of Truth:** `furniture-cutting-app-design-standalone.html`


# 1. Purpose

This document defines the exact implementation sequence for Furniture Cutting Assistant V1.

Development must be performed incrementally.

Codex must complete one phase at a time.

It must NOT:

- skip phases;

- implement later-phase functionality early without a strong technical reason;

- expand V1 scope;

- invent woodworking rules;

- introduce cloud/backend infrastructure;

- introduce predefined furniture categories;

- redesign approved UI without an implementation necessity.

Each phase must leave the project in a buildable and testable state.


# 2. Required Technology Stack

The V1 application MUST use:

```
`.NET MAUI`

`C\#`

`XAML`

`MVVM`

`CommunityToolkit.Mvvm`

`SQLite`

`Dependency Injection`
```

Primary target:

```
`Android`
```

The architecture should remain MAUI-compatible for possible future iOS support.

V1 does not require an iOS release.


# 3. Source of Truth Priority

If requirements appear ambiguous, use this priority:

```
`1. 01\_PRODUCT\_VISION.md`

`2. 02\_V1\_SCOPE.md`

`3. 03\_DOMAIN\_MODEL.md`

`4. Feature-specific specification documents`

`5. 07\_DATA\_MODEL.md`

`6. 08\_APP\_ARCHITECTURE.md`

`7. 09\_UX\_UI\_SPECIFICATION.md`

`8. Approved HTML design`

`9. 10\_LOCAL\_STORAGE\_AND\_DATA\_SAFETY.md`

`10. 11\_VALIDATION\_AND\_ERROR\_HANDLING.md`

`11. 12\_TESTING\_STRATEGY.md`

`12. 13\_IMPLEMENTATION\_PLAN.md`
```

The implementation agent must not replace explicit project requirements with its own assumptions.


# 4. Development Rule

Every phase should follow:

```
`Read relevant documentation`

`    ↓`

`Inspect existing implementation`

`    ↓`

`Implement only current phase`

`    ↓`

`Build`

`    ↓`

`Run relevant tests`

`    ↓`

`Fix current-phase regressions`

`    ↓`

`Report changes`

`    ↓`

`Stop`
```

Do not automatically continue into the next phase.


# 5. Codex Phase Report

At the end of every phase, Codex must report:

```
`1. Files created`

`2. Files modified`

`3. Features implemented`

`4. Tests added`

`5. Commands/tests executed`

`6. Results`

`7. Known limitations`

`8. Any deviation from documentation`
```

No commit or push unless explicitly requested.


# Phase 0 — Development Environment and Project Bootstrap

## Goal

Create a clean .NET MAUI project that builds and runs on Android.


## Tasks

Create the MAUI solution.

Recommended structure:

```
`FurnitureCuttingAssistant.sln`


`src/`

`    FurnitureCuttingAssistant/`


`tests/`

`    FurnitureCuttingAssistant.Tests/`
```

Configure:

```
`.NET MAUI`

`Android target`

`CommunityToolkit.Mvvm`

`SQLite dependency`

`Dependency Injection`
```


## Required Foundation

Create:

```
`App.xaml`

`App.xaml.cs`

`AppShell.xaml`

`AppShell.xaml.cs`

`MauiProgram.cs`
```

Create initial folders:

```
`Domain/`

`Application/`

`Calculations/`

`Data/`

`Features/`

`Navigation/`

`Resources/`
```


## UI

Only a temporary startup page is required.

Do NOT build production screens yet.


## Verification

Must successfully run:

```
`dotnet restore`

`dotnet build`
```

Android target must compile.


## Phase Completion Criteria

Phase 0 is complete when:

- solution builds;

- Android project launches;

- DI container works;

- test project builds;

- no business functionality exists yet.


# Phase 1 — Domain Model

## Goal

Implement the core domain without UI or SQLite coupling.


## Create Entities

```
`Project`

`FurnitureElement`

`Part`

`Material`

`EdgeBand`

`EdgeBandAssignment`

`ProjectMaterial`
```


## Create Enums

```
`MaterialType`

`EdgeBandType`

`EdgeSide`

`PartValueOrigin`
```


## Requirements

Domain classes must:

- use stable GUID IDs;

- use decimal measurements;

- remain persistence-independent;

- remain UI-independent;

- contain no furniture categories;

- contain no supplier-specific behavior.


## Do NOT Implement

```
`SQLite repositories`

`Pages`

`ViewModels`

`Calculation UI`

`Templates`

`AI`
```


## Tests

Add basic domain/validation tests where appropriate.

Verify:

- IDs;

- enum behavior;

- object relationships;

- edge orientation semantics.


# Phase 2 — Validation Foundation

## Goal

Implement reusable domain/application validation.


## Required Validation

Project:

```
`Name required`
```

FurnitureElement:

```
`Name required`

`dimensions \> 0`
```

Part:

```
`Name required`

`Quantity \>= 1`

`Length \> 0`

`Width \> 0`

`Material required`
```

Material:

```
`Name required`

`Type required`

`Thickness \> 0`
```

EdgeBand:

```
`Name required`

`Thickness \> 0`
```


## Result Model

Implement structured validation concepts such as:

```
`ValidationResult`

`ValidationError`

`ErrorCode`
```

Do not embed Serbian UI strings into core business logic.


## Tests

Implement unit tests from `11\_VALIDATION\_AND\_ERROR\_HANDLING.md`.


# Phase 3 — SQLite Infrastructure

## Goal

Implement safe local persistence.


## Required Components

```
`IDatabaseService`

`DatabaseService`

`MigrationRunner`

`SeedService`
```


## SQLite Requirements

Database stored under:

```
`FileSystem.AppDataDirectory`
```

Enable:

```
`PRAGMA foreign\_keys = ON;`
```

Use WAL if stable.


## Required Tables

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


## Migrations

Create:

```
`001\_initial\_schema`
```

Migration must be idempotently tracked.

Never delete the database during normal upgrades.


## Tests

Use temporary SQLite database.

Verify:

- schema creation;

- foreign keys;

- constraints;

- cascade behavior;

- RESTRICT behavior;

- migration tracking.


# Phase 4 — Repository Layer

## Goal

Implement persistence access behind repository interfaces.


## Interfaces

Create:

```
`IProjectRepository`

`IFurnitureElementRepository`

`IPartRepository`

`IMaterialRepository`

`IEdgeBandRepository`
```

Edge assignment persistence may live under:

```
`IPartRepository`
```

or a dedicated repository if cleaner.


## CRUD Requirements

Repositories must support all required V1 read/write operations.

All queries must be parameterized.


## Transaction Requirements

Implement transactions for:

```
`Part duplication`

`Element duplication if implemented`

`Multi-record destructive operations`
```


## Tests

Verify:

- CRUD;

- reopen persistence;

- cascade;

- RESTRICT;

- transaction rollback.


# Phase 5 — Application Services

## Goal

Create use-case layer between ViewModels and repositories.


## Required Services

```
`ProjectService`

`FurnitureElementService`

`PartService`

`MaterialService`

`EdgeBandService`

`FinalPartsListService`
```


## Responsibilities

### ProjectService

```
`Create`

`Rename`

`Delete`

`List`

`Open`

`Update note`
```

### FurnitureElementService

```
`Create`

`Update`

`Delete`

`List by project`
```

### PartService

```
`Create`

`Update`

`Delete`

`Duplicate`

`Assign material`

`Manage manual state`
```

### MaterialService

```
`Search`

`Create custom`

`Deactivate`

`Assign to project`

`Remove from project safely`
```

### EdgeBandService

```
`Search`

`Create custom`

`Assign to edge`

`Replace edge assignment`

`Remove edge assignment`
```

### FinalPartsListService

Derive project final list dynamically.


## Tests

Use mocked/fake repositories or test database.


# Phase 6 — Material and Edge Band Catalog Seed

## Goal

Provide a useful local starter catalog without supplier dependency.


## Seed Structure

Create local seed data for:

```
`Materials`

`EdgeBands`
```

Artinvest may be the initial data reference.

However runtime must remain completely offline.


## Important

Do NOT attempt to replicate every product if this slows V1.

Priority:

```
`commonly used chipboard`

`HDF / lesonit`

`worktops`

`common edge bands`
```

Manual custom creation remains the fallback.


## Seed Rules

Use stable GUIDs.

Seed must be idempotent.


## Tests

Run seeding twice.

Expected:

```
`No duplicates`

`No modified custom records`
```


# Phase 7 — Design System and Shared MAUI Components

## Goal

Translate the approved HTML design into reusable native MAUI styles/components.


## Required Style Resources

Create centralized resources:

```
`Colors.xaml`

`Typography.xaml`

`Spacing.xaml`

`Controls.xaml`
```


## Shared Components

Implement:

```
`ProjectCardView`

`MaterialCardView`

`PartCardView`

`SummaryCardView`

`DimensionInputView`

`MaterialSelectorView`

`EmptyStateView`
```

Do not yet implement every full page.


## Visual Source

Match approved HTML:

- restrained blue accent;

- neutral surfaces;

- moderate card radius;

- large readable dimensions;

- minimalist workshop style.


## Rule

Do not use WebView for production UI.

HTML is design reference only.


# Phase 8 — Main Navigation and Projects

## Goal

Implement first complete user-facing workflow.


## Screens

```
`ProjectsPage`

`NewProjectPage`

`ProjectDetailsPage`
```


## ProjectsPage

Implement:

- project list;

- most recent first;

- project card;

- empty state;

- new project CTA;

- overflow menu;

- rename;

- delete confirmation.


## NewProjectPage

Implement:

```
`Naziv projekta`

`Napomena`

`Kreiraj projekat`
```


## ProjectDetailsPage

Initially implement:

```
`Project title`

`Materials section`

`Elements section`

`Lista delova CTA`
```

Material/Element actions may navigate to incomplete placeholders until their phases are implemented.


## Tests

Verify:

- create;

- reopen;

- rename;

- delete;

- persistence after app restart.


# Phase 9 — Materials UI

## Goal

Implement full Material workflow.


## Screens

```
`ProjectMaterialsPage`

`MaterialCatalogPage`

`MaterialEditorPage`
```


## Required Features

Project materials:

```
`List assigned materials`

`Add material`

`Remove unused material`
```

Catalog:

```
`Search`

`Filter`

`Select`
```

Custom Material:

```
`Name`

`Code/decor`

`Type`

`Thickness`

`Save`
```


## Filters

At minimum:

```
`Sve`

`Iverica`

`HDF / Lesonit`

`MDF`

`Radna ploča`

`Ostalo`
```

UI may compact filters based on available space.


## Tests

Verify:

- search;

- custom creation;

- assignment;

- multiple project materials;

- referenced material protection.


# Phase 10 — Furniture Elements

## Goal

Implement generic Element workflow.


## Screens

```
`ElementEditorPage`

`ElementDetailsPage`
```


## Element Editor

Fields:

```
`Naziv elementa`

`Širina`

`Visina`

`Dubina`
```

Show dimension preview:

```
`600 × 700 × 300 mm`
```


## Critical Rule

NO furniture category selector.


## Element Details

Display:

```
`dimensions`

`part count`

`parts list`

`+ Dodaj deo`
```


## Tests

Verify:

- arbitrary names;

- valid dimensions;

- edit;

- delete;

- project relationship.


# Phase 11 — Parts

## Goal

Implement full manual Part workflow.


## Screen

```
`PartEditorPage`
```


## Fields

```
`Naziv dela`

`Količina`

`Dužina`

`Širina`

`Materijal`
```


## Required Actions

```
`Sačuvaj`

`Dupliraj`

`Obriši`

`Podesi kantovanje`
```


## Important

User can create ANY Part name.

No business logic based on names.


## Tests

Verify:

- manual Part creation;

- editing;

- duplication;

- deleting;

- Material assignment;

- decimal dimensions;

- restart persistence.


# Phase 12 — Visual Edge Banding

## Goal

Implement the signature Kantovanje interaction.


## Required Component

```
`EdgeBandBoardView`
```


## Layout

Canonical:

```
`              GORE`


`        ┌───────────────┐`

`        │               │`

`LEVO    │   564 × 280   │    DESNO`

`        │               │`

`        └───────────────┘`


`              DOLE`
```


## Mapping

```
`Top / Bottom → Length`

`Left / Right → Width`
```


## Required Interaction

User:

```
`taps edge`

`→ chooses EdgeBand`

`→ confirms`

`→ selected edge is highlighted`
```


## Edge Picker

Implement bottom-sheet-like interaction.

Options:

```
`Bez kanta`

`EdgeBand list`

`+ Dodaj kant ručno`
```


## Critical Rules

No automatic banding.

Different edges may use different EdgeBands.


## Tests

Verify:

- each edge;

- multiple edges;

- replacement;

- removal;

- persistence;

- duplication.


# Phase 13 — Edge Band Catalog Management

## Goal

Complete EdgeBand catalog and custom entry workflow.


## Features

```
`Search EdgeBands`

`Create custom EdgeBand`

`Deactivate EdgeBand`

`Protect referenced entries`
```


## Fields

```
`Name`

`Code/decor`

`Type`

`Thickness`
```


# Phase 14 — Final Parts List

## Goal

Implement project-level final review.


## Screen

```
`FinalPartsListPage`
```


## Required Views

Segmented control:

```
`Po elementu`

`Po materijalu`
```


## Display

Each Part card must show:

```
`Name`

`Quantity`

`Dimensions`

`Material`

`Thickness`

`EdgeBand summary`
```


## Summary

Show:

```
`element count`

`different part count`

`total physical piece count`
```


## Critical Rule

Final list is DERIVED.

Do not persist a final list table.


## Tests

Verify:

- correct grouping;

- correct totals;

- edit propagation;

- no stale data;

- edge information preserved.


# Phase 15 — Generic Calculation Foundation

## Goal

Implement only validated generic calculations.


## Required Calculator

Implement internal-dimension calculation:

```
`ExternalDimension`

`- FirstBoundaryThickness`

`- SecondBoundaryThickness`
```


## Example

```
`600 - 18 - 18 = 564`
```


## Important

Calculation must be reusable.

Do NOT implement:

```
`KitchenCalculator`

`WardrobeCalculator`

`ShoeCabinetCalculator`
```


## Result

Use structured calculation result.

Example:

```
`Success`

`Value`

`ErrorCode`
```


## Manual Override

Calculated values must remain editable.

Track:

```
`ValueOrigin`

`IsManuallyModified`
```


## Tests

All P0 calculation tests from `12\_TESTING\_STRATEGY.md`.


# Phase 16 — Calculation Convenience UI

## Goal

Expose only safe generic calculation helpers.


## Important

This phase must remain small.

Examples may include:

```
`Izračunaj unutrašnju meru`
```

when boundaries/material thickness are explicitly supplied.


## Reinforcement Convenience

If included:

```
`Length = explicit internal width`

`Suggested second dimension = 100 mm`
```

100 mm remains editable.

This is convenience only.


## Forbidden

Do not automate unvalidated:

```
`Front formulas`

`Shelf depth`

`Back panels`

`Drawer sizes`

`Worktops`

`Plinths`

`Hardware`
```


# Phase 17 — Validation and Error UI

## Goal

Apply final documented validation behavior throughout production screens.


## Implement

- field validation;

- destructive validation;

- persistence errors;

- missing entity states;

- calculation errors;

- referenced Material/EdgeBand protection.


## Reference

Follow:

```
`11\_VALIDATION\_AND\_ERROR\_HANDLING.md`
```

exactly.


# Phase 18 — Data Safety and Lifecycle Hardening

## Goal

Ensure real-world persistence reliability.


## Verify

```
`App background`

`App process termination`

`App restart`

`Database reopen`

`Migration startup`

`Seed update`
```


## Implement

Controlled error states for:

```
`DB initialization failure`

`Migration failure`

`Save failure`
```


## Critical

Never automatically delete/reset database on failure.


# Phase 19 — UI Fidelity Pass

## Goal

Compare MAUI app against approved HTML screen by screen.


## Compare

```
`Projects`

`New Project`

`Project Overview`

`Project Materials`

`Material Catalog`

`Custom Material`

`New Element`

`Element Overview`

`Part Editor`

`Kantovanje`

`EdgeBand Bottom Sheet`

`Element Parts`

`Final Parts List`

`Empty State`

`Delete Dialog`

`Validation State`
```


## Adjust

- spacing;

- typography;

- card hierarchy;

- button sizing;

- touch targets;

- selected states;

- edge interaction;

- safe-area padding.


## Do Not

Redesign approved workflow during polish.


# Phase 20 — Full Regression Test

## Goal

Run complete test suite and fix regressions.


## Required

```
`dotnet build`

`dotnet test`
```

All P0 tests must pass.


## Required Integration Tests

Verify:

- SQLite schema;

- migrations;

- seed idempotence;

- cascade;

- RESTRICT;

- transactions;

- full project persistence.


# Phase 21 — Golden Path Acceptance

## Goal

Perform the complete scenario defined in:

```
`12\_TESTING\_STRATEGY.md`
```


## Create

```
`Test Kuhinja`
```

Materials:

```
`Iverica Bela 18 mm`

`HDF Beli 3 mm`

`ABS Bela 0.8 mm`

`ABS Bela 2.0 mm`
```

Element:

```
`V1 — Viseći element`

`600 × 700 × 300 mm`
```

Parts:

```
`Stranica`

`Dno`

`Polica`

`Ojačanje`

`Poleđina`
```

Use documented test values only as acceptance data.


## Verify

- dimensions;

- materials;

- quantity;

- edge banding;

- editing;

- duplication;

- final list;

- restart persistence.


# Phase 22 — Real Android Device Verification

## Goal

Install on actual Android hardware.


## Verify

- startup;

- navigation;

- keyboard;

- screen scaling;

- numeric input;

- SQLite persistence;

- edge tap targets;

- bottom-sheet interaction;

- app background/restart.


## Workshop-Focused Check

Ensure:

- dimensions easy to read;

- controls easy to tap;

- no tiny buttons;

- no clipped cards;

- no keyboard overlap.


# Phase 23 — Release Build

## Goal

Create the first installable V1 build.


## Android Output

Generate signed release APK.

Optionally also generate:

```
`AAB`
```

for future store use, but AAB is not a V1 requirement.


## Required

Release build must:

- use production configuration;

- contain no development-only test UI;

- contain no external API dependency;

- contain no secrets;

- initialize existing database safely.


# Phase 24 — V1 Release Verification

## Before Delivery

Verify on clean install:

```
`Install`

`Open`

`Create Project`

`Create Material`

`Create Element`

`Create Part`

`Configure Kant`

`Open Final List`

`Restart`

`Verify persistence`
```


## Upgrade Simulation

If possible:

```
`Install prior test build`

`Create data`

`Install release build over it`

`Verify data survives`
```

This validates migration behavior.


# 25. Explicitly Deferred Features

Do NOT implement during these phases unless scope is intentionally updated:

```
`AI furniture recognition`

`Camera`

`AR measurement`

`Image measurement`

`3D design`

`CAD`

`Sheet nesting`

`Cutting optimization`

`Cloud`

`Accounts`

`Authentication`

`Supplier API`

`Artinvest sync`

`Inventory`

`Prices`

`Payments`

`Subscriptions`

`Analytics`

`Push notifications`

`Commercial multi-user functionality`
```


# 26. Future Template Compatibility

Do not implement templates unless all V1 required functionality is stable and there is spare time.

However existing architecture must remain compatible with:

```
`Save as Template`

`Apply Template`
```

Templates eventually create normal:

```
`FurnitureElement`

`Part`
```

objects.


# 27. Deadline Rule

When time becomes limited:

Do not remove architectural boundaries.

Instead reduce optional functionality.

Priority:

```
`1. Projects`

`2. Persistence`

`3. Materials`

`4. Elements`

`5. Parts`

`6. Kantovanje`

`7. Final List`

`8. Validation`

`9. Calculation convenience`

`10. Visual polish`

`11. Optional extras`
```


# 28. Minimum Viable Release

If deadline pressure becomes severe, V1 may still release if it reliably supports:

```
`Project`

`→ Materials`

`→ Generic Element`

`→ Manual Parts`

`→ Manual Dimensions`

`→ Material Assignment`

`→ Visual Kantovanje`

`→ Final Parts List`

`→ Local Persistence`
```

This remains a useful product.

Do NOT ship incorrect automation merely to increase feature count.


# 29. No Dead-End Rule

Every implementation choice must satisfy:

> Can this still support arbitrary custom furniture without introducing a new furniture category?

And:

> Can future automation populate the same Part model without rewriting V1?

If either answer is no, reconsider the implementation.


# 30. Codex Implementation Discipline

Codex must:

1. Read documentation before each phase.

2. Inspect the current repository.

3. Implement only requested phase.

4. Preserve existing functionality.

5. Add tests for new business-critical behavior.

6. Run build/tests.

7. Report exact failures if any.

8. Fix only failures caused by the current phase unless explicitly asked otherwise.

9. Never invent woodworking formulas.

10. Never introduce furniture-specific domain subclasses.

11. Never hardcode 18 mm.

12. Never make Artinvest a runtime dependency.

13. Never bypass repositories from ViewModels.

14. Never put business logic in XAML code-behind.

15. Never silently overwrite manual values.

16. Never reset user data to solve a migration issue.

17. Stop after reporting the completed phase.


# 31. Release Definition of Done

Furniture Cutting Assistant V1 is complete when:

- Android MAUI release build succeeds;

- Project CRUD works;

- SQLite persistence works across restart;

- multiple Materials are supported;

- Material thickness is arbitrary;

- generic Elements work;

- generic Parts work;

- manual dimensions work;

- Part duplication works;

- visual edge banding works on all four edges;

- different EdgeBands per edge work;

- final list correctly represents current Parts;

- grouping by Element works;

- grouping by Material works;

- validation prevents invalid manufacturing data;

- no known P0 bug remains;

- Golden Path passes;

- actual Android-device test passes;

- UI is acceptably faithful to approved HTML design;

- signed APK can be installed successfully.


# 32. Final Implementation Principle

V1 development should optimize for:

**reliable real-world usefulness, not feature count.**

The correct implementation is the smallest implementation that:

- protects manufacturing data;

- remains generic;

- preserves manual control;

- matches the approved workflow;

- leaves room for future automation.

