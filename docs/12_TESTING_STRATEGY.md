# Furniture Cutting Assistant — Testing Strategy

**Document:** `12\_TESTING\_STRATEGY.md`  
**Version:** 1.0  
**Status:** V1 Testing and Acceptance Specification  
**Platform:** .NET MAUI — Android-first  
**Primary Goal:** Verify that V1 is reliable enough for real workshop use


## 1. Purpose

This document defines the testing strategy for Furniture Cutting Assistant V1.

The application generates and stores dimensions that will be used for real furniture manufacturing.

Testing must therefore prioritize correctness over superficial UI perfection.

The highest-risk failures are:

```
`Wrong dimensions`

`Wrong quantity`

`Wrong material`

`Wrong edge banding`

`Lost project data`

`Incorrect final parts list`

`Silent database corruption`
```

A visually correct application with unreliable manufacturing data is not acceptable.


# 2. Testing Philosophy

V1 testing uses four levels:

```
`Unit Tests`

`    ↓`

`Integration Tests`

`    ↓`

`UI / Workflow Tests`

`    ↓`

`Real Device Acceptance Test`
```

Not every UI interaction requires automated testing.

Business-critical logic does.


# 3. Priority Levels

Tests should be classified as:

### P0 — Critical

Failure means V1 cannot be released.

Examples:

- wrong dimension calculation;

- lost Part;

- incorrect Material;

- incorrect edge mapping;

- broken database migration;

- incorrect final list.

### P1 — Important

Must normally pass before release.

Examples:

- validation;

- duplicate Part;

- project deletion;

- material search;

- navigation.

### P2 — Polish

Useful but not release-blocking unless severe.

Examples:

- animation;

- subtle spacing;

- dark-mode visual differences.


# Unit Tests

## 4. Unit Test Scope

Unit tests must cover logic that can be tested without launching MAUI.

Primary targets:

```
`Calculations`

`Validation`

`Application services`

`Manual override behavior`

`Final list transformation/grouping`

`Edge-band semantics`
```


# 5. Internal Dimension Calculation

Approved formula:

```
`Internal Dimension =`

`External Dimension`

`- First Boundary Thickness`

`- Second Boundary Thickness`
```

Test:

```
`External = 600`

`Left = 18`

`Right = 18`


`Expected = 564`
```

Result:

```
`600 - 18 - 18 = 564`
```

Must pass.

**Priority:** P0


# 6. Asymmetric Thickness

Test:

```
`External = 600`

`Left = 18`

`Right = 25`


`Expected = 557`
```

Must not assume equal thickness.

**Priority:** P0


# 7. Invalid Calculation

Test:

```
`External = 30`

`Left = 18`

`Right = 18`


`Result = -6`
```

Expected:

```
`Calculation failure`
```

No valid dimension may be returned.

**Priority:** P0


# 8. Missing Calculation Input

Example:

```
`External = 600`

`Left = null`

`Right = 18`
```

Expected:

```
`Controlled calculation failure`
```

No guessed thickness.

**Priority:** P0


# 9. Decimal Dimensions

Example:

```
`External = 600.5`

`Left = 18`

`Right = 18`


`Expected = 564.5`
```

Precision must be preserved.

**Priority:** P0


# Part Validation Tests

## 10. Valid Part

```
`Name = Polica`

`Quantity = 2`

`Length = 564`

`Width = 280`

`Material = valid`
```

Expected:

```
`Valid`
```


## 11. Empty Name

Expected error:

```
`PART\_NAME\_REQUIRED`
```


## 12. Quantity Zero

```
`Quantity = 0`
```

Expected:

```
`Invalid`
```


## 13. Negative Quantity

```
`Quantity = -1`
```

Expected:

```
`Invalid`
```


## 14. Zero Dimension

```
`Length = 0`
```

Expected:

```
`Invalid`
```


## 15. Negative Dimension

```
`Width = -20`
```

Expected:

```
`Invalid`
```


## 16. Missing Material

Expected:

```
`Invalid`

`MATERIAL\_REQUIRED`
```

All Part validation tests are at least P1.

Dimension/material integrity tests are P0.


# Manual Override Tests

## 17. Calculated Part

Given:

```
`ValueOrigin = calculated`

`IsManuallyModified = false`

`Length = 564`
```

Changing source dimensions may allow recalculation.


## 18. Manual Modification

After user changes:

```
`Length:`

`564 → 560`
```

Expected:

```
`IsManuallyModified = true`
```

**Priority:** P0


## 19. Manual Value Protection

Given:

```
`IsManuallyModified = true`
```

a normal recalculation operation must not silently overwrite the value.

**Priority:** P0


# Edge Band Tests

## 20. Edge Mapping

For:

```
`Length = 720`

`Width = 560`
```

verify:

```
`Top    → 720`

`Bottom → 720`

`Left   → 560`

`Right  → 560`
```

**Priority:** P0


## 21. Single Assignment

Given:

```
`Part A`

`Right → ABS Bela 0.8`
```

Expected:

```
`Right assigned correctly`

`Other edges empty`
```


## 22. Four Assignments

Test independent assignments to:

```
`Top`

`Right`

`Bottom`

`Left`
```

All must persist independently.


## 23. Different Edge Bands

Example:

```
`Top → ABS Bela 0.8`

`Right → ABS Bela 2.0`

`Bottom → none`

`Left → ABS Hrast 0.8`
```

Expected exact preservation.

**Priority:** P0


## 24. Replace Edge Band

Before:

```
`Right → ABS Bela 0.8`
```

After:

```
`Right → ABS Bela 2.0`
```

Expected:

- only one Right assignment;

- old assignment replaced.


## 25. Remove Edge Band

Selecting:

```
`Bez kanta`
```

must remove the assignment.


## 26. Duplicate Assignment

Attempting two assignments for:

```
`Part + Right`
```

must fail at service/database level.


# Part Equality / Grouping Tests

## 27. Same Dimensions, Different Material

These Parts are not equivalent:

```
`564 × 280`

`K110SM Bela`
```

and:

```
`564 × 280`

`Hrast`
```


## 28. Same Dimensions, Different Edge Banding

These Parts are not equivalent:

```
`564 × 280`

`Right banded`
```

and:

```
`564 × 280`

`Left banded`
```

**Priority:** P0


## 29. Same Manufacturing Properties

Equivalent Parts may be grouped only when all relevant manufacturing properties match.

Grouping must never lose:

- material;

- dimensions;

- edge assignments.


# Final Parts List Tests

## 30. Final List Is Derived

Create:

```
`Project`

` ├── Element A`

` │    ├── Part 1`

` │    └── Part 2`

` └── Element B`

`      └── Part 3`
```

Expected final list:

```
`3 current Parts represented`
```

No separate persisted final-list records.


## 31. Edit Propagation

Change:

```
`Part 1`

`564 → 560`
```

Rebuild final list.

Expected:

```
`560`
```

No stale `564` value.

**Priority:** P0


## 32. Group by Element

Verify every Part appears under the correct Element.


## 33. Group by Material

Verify every Part appears under the correct Material.


## 34. Quantity Totals

Example:

```
`Stranica ×2`

`Dno ×1`

`Polica ×3`
```

Expected total:

```
`6 komada`
```

**Priority:** P0


# Integration Tests

## 35. Integration Test Scope

Integration tests should use a temporary SQLite database.

They verify:

```
`Repositories`

`Migrations`

`Foreign keys`

`Transactions`

`Seed logic`

`Cascade rules`

`RESTRICT rules`
```


# 36. Database Creation

Fresh database:

```
`Initialize`
```

Expected:

- all required tables created;

- migration version recorded;

- foreign keys enabled.

**Priority:** P0


# 37. Migration Idempotence

Run initialization twice.

Expected:

```
`Migration 001 applied once`
```

No duplicate schema operations.


# 38. Seed Idempotence

Run catalog seeding twice.

Expected:

```
`No duplicate seeded Materials`

`No duplicate seeded EdgeBands`
```

**Priority:** P0


# 39. Project Persistence

Create:

```
`Project A`
```

Close database.

Reopen.

Expected:

```
`Project A exists`
```

**Priority:** P0


# 40. Full Project Persistence

Create:

```
`Project`

`→ Element`

`→ Part`

`→ Material`

`→ Edge Assignment`
```

Close/reopen database.

Expected:

All relationships remain correct.

**Priority:** P0


# 41. Project Cascade Delete

Create full Project hierarchy.

Delete Project.

Expected removed:

```
`Project`

`Furniture Elements`

`Parts`

`ProjectMaterial relationships`

`EdgeBandAssignments`
```

Expected preserved:

```
`Materials`

`EdgeBands`
```

**Priority:** P0


# 42. Element Cascade Delete

Delete Element.

Expected:

```
`Element deleted`

`Parts deleted`

`Part EdgeBandAssignments deleted`
```

Other Project data preserved.


# 43. Part Cascade Delete

Delete Part.

Expected:

```
`Part deleted`

`EdgeBandAssignments deleted`
```


# 44. Material Restrict

Material is referenced by Part.

Attempt hard delete.

Expected:

```
`Rejected`
```

**Priority:** P0


# 45. EdgeBand Restrict

EdgeBand is referenced.

Attempt hard delete.

Expected:

```
`Rejected`
```


# 46. Duplicate Part Transaction

Original:

```
`Polica`

`564 × 280`

`Material A`


`Top → EdgeBand A`

`Right → EdgeBand B`
```

Duplicate.

Expected:

- new Part ID;

- same manufacturing properties;

- new EdgeAssignment IDs;

- assignments reference duplicated Part.


# 47. Duplicate Failure Rollback

Force assignment-copy failure.

Expected:

```
`No duplicated Part remains.`
```

**Priority:** P0


# 48. Inactive Material Persistence

Deactivate a referenced Material.

Expected:

- existing Part still references it;

- Part loads correctly;

- Material marked inactive.


# UI / Workflow Tests

## 49. UI Test Philosophy

Automated MAUI UI tests are useful but should not consume disproportionate V1 development time.

Critical workflows must at minimum be manually verified on an Android device/emulator.


# 50. Workflow — Create Project

Steps:

```
`Launch app`

`→ Projekti`

`→ + Novi projekat`

`→ enter name`

`→ Kreiraj projekat`
```

Expected:

```
`Project Overview opens`

`Project persists`
```

**Priority:** P0


# 51. Workflow — Add Material

```
`Project Overview`

`→ Materijali`

`→ Dodaj`

`→ Catalog`

`→ Select Material`
```

Expected:

Material appears in Project.


# 52. Workflow — Custom Material

```
`Material Catalog`

`→ Dodaj materijal ručno`

`→ Enter data`

`→ Save`
```

Expected:

- Material created;

- available locally;

- selectable by Parts.


# 53. Workflow — Create Element

```
`Project`

`→ + Dodaj element`

`→ enter Name`

`→ Width`

`→ Height`

`→ Depth`

`→ Kreiraj`
```

Expected:

Element appears in Project.

**Priority:** P0


# 54. Workflow — Create Part

```
`Element`

`→ + Dodaj deo`

`→ Name`

`→ Quantity`

`→ Length`

`→ Width`

`→ Material`

`→ Save`
```

Expected:

Part appears with correct:

- quantity;

- dimensions;

- material.

**Priority:** P0


# 55. Workflow — Kantovanje

```
`Open Part`

`→ Podesi kantovanje`

`→ tap Right`

`→ choose ABS 0.8`

`→ confirm`
```

Expected:

```
`Right edge visually selected`

`Part summary displays Desno`

`Assignment persists`
```

**Priority:** P0


# 56. Workflow — Multiple Edges

Assign:

```
`Top → ABS 0.8`

`Right → ABS 2.0`
```

Expected both remain independently visible.


# 57. Workflow — Remove Edge

```
`Tap selected edge`

`→ Bez kanta`
```

Expected:

- assignment removed;

- board updates;

- Part summary updates.


# 58. Workflow — Edit Part

Change:

```
`564 × 280`
```

to:

```
`560 × 275`
```

Expected:

- values persist;

- existing edge assignments remain on semantic edges;

- final list updates.


# 59. Workflow — Duplicate Part

Duplicate a banded Part.

Expected duplicate contains:

- dimensions;

- Material;

- edge assignments.

Changing duplicate afterward must not modify original.


# 60. Workflow — Final List

```
`Project`

`→ Lista delova`
```

Verify:

```
`Po elementu`

`Po materijalu`
```

Both grouping modes must represent the same underlying Parts.

**Priority:** P0


# Validation UI Tests

## 61. Invalid Part

Try:

```
`Name = empty`

`Quantity = 0`

`Length = -12`

`Width = empty`

`Material = none`
```

Expected inline errors matching approved UI.

The application must not save the Part.


# 62. Decimal Input

Enter:

```
`18,5`
```

where decimal dimensions are supported.

Expected:

- accepted;

- parsed correctly;

- displayed consistently.

Also verify reasonable handling of:

```
`18.5`
```


# 63. Keyboard Test

Numeric dimension field must open an appropriate numeric keyboard.

Verify important actions remain reachable when keyboard is visible.


# Delete Tests

## 64. Delete Project Cancel

```
`Delete`

`→ confirmation`

`→ Odustani`
```

Expected:

Project remains untouched.


# 65. Delete Project Confirm

```
`Delete`

`→ Obriši projekat`
```

Expected:

- Project removed;

- owned data removed;

- shared catalog preserved.


# 66. Referenced Material Delete

Attempt to delete Material currently used by Part.

Expected user-facing explanation.

No data changes.


# Device Tests

## 67. Primary Real Device

Before declaring V1 finished, install the application on the actual Android phone that will be used in normal work if available.

An emulator alone is not sufficient for final acceptance.


# 68. Screen Sizes

At minimum manually inspect:

```
`small/normal Android phone width`

`target user's actual phone`
```

Verify:

- no clipped dimensions;

- no overlapping text;

- buttons reachable;

- cards readable;

- bottom navigation safe.


# 69. Workshop Usability

Test under realistic conditions.

Check:

- text readable quickly;

- tap targets sufficiently large;

- kantovanje edges easy to tap;

- numeric entry does not require unnecessary precision;

- critical dimensions visually stand out.


# 70. App Background Test

Workflow:

```
`Edit/save Part`

`→ put app in background`

`→ wait`

`→ return`
```

Expected data remains.


# 71. Process Restart Test

Workflow:

```
`Create data`

`→ fully terminate app`

`→ reopen`
```

Expected all completed operations remain.

**Priority:** P0


# 72. Device Restart Test

Recommended before release:

```
`Create test Project`

`→ restart Android device`

`→ reopen app`
```

Expected data remains intact.


# Visual Acceptance

## 73. HTML Reference

The approved HTML design is the visual source of truth.

For each implemented screen compare:

```
`HTML reference`

`vs`

`MAUI implementation`
```

Focus on:

- hierarchy;

- spacing;

- cards;

- typography;

- actions;

- navigation;

- selected states;

- validation;

- bottom sheet;

- edge board.

Do not reject harmless native rendering differences.


# 74. Critical Visual Components

Highest visual priority:

```
`Project cards`

`Dimension inputs`

`Part cards`

`Material selector`

`EdgeBandBoardView`

`EdgeBand bottom sheet`

`Final parts list`

`Validation state`
```


# Regression Tests

## 75. Regression Principle

When a bug is found in business-critical logic:

```
`Fix bug`

`+`

`Add test reproducing bug`
```

where reasonably possible.

Do not repeatedly rely on manual memory for known regressions.


# 76. Calculation Regression

Every newly added calculation rule must include tests before being considered production-ready.

No woodworking formula should be introduced without examples verified against expected real-world results.


# 77. Migration Regression

Every new schema migration must test upgrading from the previous schema version.

Do not test only fresh installation.


# V1 Acceptance Scenario

## 78. Golden Path Project

Before release, perform one complete realistic scenario.

Create:

```
`Project:`

`Test Kuhinja`
```

Add materials:

```
`Iverica Bela · 18 mm`

`HDF Beli · 3 mm`

`ABS Bela · 0.8 mm`

`ABS Bela · 2.0 mm`
```


## 79. Add First Element

Create:

```
`V1 — Viseći element`


`Width:`

`600 mm`


`Height:`

`700 mm`


`Depth:`

`300 mm`
```


## 80. Add Example Parts

Example test data:

```
`Stranica`

`Quantity: 2`

`700 × 300`

`Iverica Bela · 18 mm`

`Dno`

`Quantity: 1`

`564 × 300`

`Iverica Bela · 18 mm`

`Polica`

`Quantity: 2`

`564 × 280`

`Iverica Bela · 18 mm`

`Ojačanje`

`Quantity: 1`

`564 × 100`

`Iverica Bela · 18 mm`
```

These values are test data, not universal furniture rules.


# 81. Add Back Panel Example

Example:

```
`Poleđina`

`Quantity: 1`

`700 × 600`

`HDF Beli · 3 mm`
```

This is acceptance-test data only.

It must not become an automatic back-panel formula.


# 82. Add Edge Banding

For example:

```
`Polica`


`Top → ABS Bela 0.8`

`Right → ABS Bela 0.8`
```

Verify both visual and persisted state.


# 83. Edit Test

Change:

```
`Polica width:`

`280 → 275`
```

Verify:

- Part updates;

- edge assignments remain;

- final list updates.


# 84. Duplicate Test

Duplicate:

```
`Ojačanje`
```

Verify independent copy.

Then delete duplicate.

Original must remain unchanged.


# 85. Final List Verification

Open:

```
`Lista delova`
```

Check:

```
`Po elementu`
```

Then:

```
`Po materijalu`
```

Verify:

- all Parts present;

- quantities correct;

- dimensions correct;

- materials correct;

- edge banding correct.


# 86. Persistence Verification

After Golden Path is complete:

```
`Close app completely`

`→ reopen`

`→ open Test Kuhinja`
```

Every value must remain unchanged.


# 87. Delete Verification

Delete `Test Kuhinja`.

Verify:

```
`Project removed`

`Elements removed`

`Parts removed`

`Assignments removed`
```

Verify catalog still contains:

```
`Iverica Bela`

`HDF Beli`

`ABS Bela`
```


# Release Gate

## 88. V1 Must Not Ship If

Any of these are known:

1. Parts disappear after restart.

2. Dimensions change unexpectedly.

3. Edge orientation is incorrect.

4. Edge assignments are lost.

5. Final list displays stale dimensions.

6. Final list omits Parts.

7. Quantity totals are incorrect.

8. Materials become incorrectly reassigned.

9. Project deletion damages shared catalog data.

10. Database migration can erase Projects.

11. Invalid dimensions can enter final manufacturing data.

12. Manual overrides can be silently overwritten.

These are release-blocking P0 defects.


# 89. V1 May Ship With

Minor issues may be accepted if they do not affect correctness or basic usability.

Examples:

```
`Minor animation imperfection`

`Small spacing difference from HTML`

`Dark-mode visual inconsistency`

`Non-critical transition polish`
```

They should be recorded for later improvement.


# 90. Testing Priority Under Deadline

If development time becomes limited, testing priority is:

```
`1. Data persistence`

`2. Part dimensions`

`3. Materials`

`4. Edge banding`

`5. Final parts list`

`6. Validation`

`7. Project/Element CRUD`

`8. Navigation`

`9. Visual fidelity`

`10. Animation/polish`
```

Never sacrifice manufacturing correctness to finish visual polish.


# 91. Definition of Tested V1

V1 is considered tested when:

- all P0 unit tests pass;

- all P0 integration tests pass;

- Golden Path passes;

- persistence survives full app restart;

- the final parts list matches source Parts;

- edge banding is correct;

- no known data-loss bug exists;

- the primary workflow works on a real Android device;

- implementation is acceptably faithful to the approved HTML design.


# 92. Final Testing Principle

The most important question is not:

> “Does the app look finished?”

It is:

> “Can the user trust the dimensions and data shown by the app enough to use them during real furniture work?”

If the answer is not yes, V1 is not finished.

