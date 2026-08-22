# Furniture Cutting Assistant — Validation and Error Handling

**Document:** `11\_VALIDATION\_AND\_ERROR\_HANDLING.md`  
**Version:** 1.0  
**Status:** V1 Validation and Failure-Handling Specification  
**Platform:** .NET MAUI — Android-first  
**Language:** Serbian (Latin)


## 1. Purpose

This document defines how Furniture Cutting Assistant validates user input, protects domain integrity, and communicates errors.

The application must prevent invalid manufacturing data from being saved while keeping validation simple and understandable.

The user should always know:

- what is wrong;

- where the problem is;

- how to fix it.


## 2. Validation Principles

Validation must be:

1. immediate where practical;

2. field-specific;

3. written in clear Serbian;

4. non-technical;

5. consistent across screens;

6. strict enough to protect manufacturing data;

7. permissive enough not to block unusual but valid furniture work.


## 3. Validation Layers

Use three validation layers.

### UI Validation

Provides fast feedback while editing.

### Application / Domain Validation

Prevents invalid business state.

### Database Constraints

Final integrity safety layer.

All three are required.


# Project Validation

## 4. Project Name

Required.

Invalid:

```
`""`

`"   "`
```

Valid:

```
`Kuhinja Petrović`

`Garderober`

`Elementi za hodnik`
```

Error:

```
`Unesi naziv projekta.`
```


## 5. Project Note

Optional.

No special validation is required beyond safe text handling.

Do not apply unnecessary restrictive length limits unless required by implementation.


# Furniture Element Validation

## 6. Element Name

Required.

Error:

```
`Unesi naziv elementa.`
```


## 7. Element Width

If provided as a finalized dimension, it must be:

```
`\> 0`
```

Error:

```
`Širina mora biti veća od 0.`
```


## 8. Element Height

Must be:

```
`\> 0`
```

Error:

```
`Visina mora biti veća od 0.`
```


## 9. Element Depth

Must be:

```
`\> 0`
```

Error:

```
`Dubina mora biti veća od 0.`
```


## 10. Temporary Empty Element Fields

While the user is actively editing, a field may temporarily be empty.

Do not immediately persist invalid state.

The form becomes valid only after required dimensions are entered.


# Part Validation

## 11. Part Name

Required.

Error:

```
`Unesi naziv dela.`
```


## 12. Quantity

Required integer.

Must satisfy:

```
`\>= 1`
```

Invalid examples:

```
`0`

`-1`

`1.5`

`abc`
```

Error:

```
`Količina mora biti najmanje 1.`
```

The approved UI may use shorter inline text:

```
`Najmanje 1.`
```


## 13. Part Length

Required.

Must satisfy:

```
`\> 0`
```

Error:

```
`Dužina mora biti veća od 0.`
```

Short inline version:

```
`Mora biti veće od 0.`
```


## 14. Part Width

Required.

Must satisfy:

```
`\> 0`
```

Error:

```
`Širina mora biti veća od 0.`
```

If empty:

```
`Unesi širinu.`
```


## 15. Material Assignment

Every finalized Part must reference a valid Material.

Error:

```
`Materijal je obavezan.`
```

The user should be directed to the Material selector.


## 16. Inactive Material

Existing Parts may continue using inactive Materials.

However, inactive Materials should normally not be assignable to new Parts.

If a Part already references one:

```
`Materijal više nije aktivan u katalogu, ali ostaje sačuvan na ovom delu.`
```

Do not force automatic replacement.


# Material Validation

## 17. Material Name

Required.

Error:

```
`Unesi naziv materijala.`
```


## 18. Material Code / Decor

Optional.

The application must not require every material to have a supplier code.


## 19. Material Type

Required.

Error:

```
`Izaberi tip materijala.`
```


## 20. Material Thickness

Required.

Must satisfy:

```
`\> 0`
```

Error:

```
`Debljina mora biti veća od 0.`
```

Decimal values are valid.

Examples:

```
`0.8`

`3`

`18`

`38`
```


## 21. Duplicate Material Names

Duplicate names are allowed.

Do not block creation solely because another Material has the same visible name.

Different codes, thicknesses, or suppliers may justify duplicate names.


# Edge Band Validation

## 22. Edge Band Name

Required for custom EdgeBands.

Error:

```
`Unesi naziv kanta.`
```


## 23. Edge Band Type

Required if type is exposed during creation.

Error:

```
`Izaberi tip kanta.`
```


## 24. Edge Band Thickness

Must be valid numeric input.

Preferred rule:

```
`\> 0`
```

Error:

```
`Debljina kanta mora biti veća od 0.`
```


## 25. Edge Assignment

An assignment is valid only when:

- Part exists;

- EdgeSide is valid;

- EdgeBand exists.

Only one EdgeBand may exist per:

```
`Part + EdgeSide`
```


## 26. Removing Edge Band

Selecting:

```
`Bez kanta`
```

is always valid.

No confirmation required.


# Calculation Validation

## 27. Required Calculation Inputs

Before calculation, verify all required source inputs.

Example internal dimension rule requires:

- external dimension;

- first boundary thickness;

- second boundary thickness.

If one input is missing:

```
`Nedostaju podaci za izračunavanje.`
```


## 28. Invalid Calculation Result

Calculated result must be:

```
`\> 0`
```

Example:

```
`30 - 18 - 18 = -6`
```

Reject.

User-facing error:

```
`Nije moguće izračunati meru.`


`Debljina stranica je veća od dostupne mere.`
```


## 29. Calculation Must Not Guess

If required construction information is unknown:

```
`do not calculate`
```

Request manual value instead.

A missing automation is not an error.


# Manual Override Validation

## 30. Manual Value

A manually overridden value must still pass normal dimensional validation.

Example:

```
`Calculated: 564 mm`

`Manual: 0 mm`
```

Invalid.

Manual override does not bypass basic physical validation.


## 31. Manual Override Protection

If recalculation may overwrite a manual value, do not perform the overwrite silently.

Future warning:

```
`Neki delovi imaju ručno izmenjene mere.`


`Zadrži ručne mere`

`Ponovo izračunaj`
```


# Delete Validation

## 32. Delete Project

Requires confirmation.

If delete fails:

```
`Projekat nije obrisan.`

`Pokušaj ponovo.`
```

The UI must not remove the Project card until persistence confirms success.


## 33. Delete Element

If Element contains Parts, show confirmation.

Example:

```
`Obriši element?`


`Biće obrisano 7 delova iz ovog elementa.`
```


## 34. Delete Material

If referenced:

```
`Ovaj materijal se koristi u postojećim delovima i ne može biti obrisan.`
```

Offer deactivation where applicable.


## 35. Delete Edge Band

If referenced:

```
`Ovaj kant se koristi na postojećim delovima i ne može biti obrisan.`
```

Offer deactivation.


# Project Material Removal

## 36. Remove Material From Project

If no Parts use it:

```
`remove relationship`
```

If Parts still use it:

```
`Materijal se koristi na delovima ovog projekta.`


`Promeni materijal na tim delovima pre uklanjanja.`
```

Do not silently reassign Parts.


# Form Behavior

## 37. Validation Timing

Prefer validation:

- when leaving a field;

- on Save/Create action;

- immediately for obviously impossible numeric values.

Avoid showing all errors before the user has interacted with a fresh form.


## 38. Error Placement

Show errors directly below the related field.

Example:

```
`Dužina`

`\[ -12 mm \]`

`Mora biti veće od 0.`
```

Do not show one generic error banner when a specific field can be highlighted.


## 39. Invalid Styling

Use:

- destructive border;

- destructive helper text.

Do not rely on red color alone.

The input must remain clearly identifiable as invalid.


## 40. Form-Level Error

Use a form-level error only when the issue is not tied to one field.

Example:

```
`Deo nije sačuvan.`

`Proveri podatke i pokušaj ponovo.`
```


# Persistence Errors

## 41. Save Failure

If valid input cannot be persisted:

```
`Podaci nisu sačuvani.`

`Pokušaj ponovo.`
```

Do not navigate away as if the operation succeeded.


## 42. Load Failure

If a Project cannot be loaded:

```
`Projekat nije moguće otvoriti.`

`Pokušaj ponovo.`
```

If it no longer exists:

```
`Projekat više ne postoji.`
```

Navigate safely back to Projects.


## 43. Part Load Failure

If a Part ID is invalid or missing:

```
`Deo više ne postoji.`
```

Return to the Element screen.


# Database Initialization Errors

## 44. Initialization Failure

If SQLite initialization fails:

```
`Aplikacija nije uspela da pripremi podatke.`


`Pokušaj ponovo da pokreneš aplikaciju.`
```

Do not continue normal operations against an uninitialized database.


## 45. Migration Failure

Display:

```
`Aplikacija nije uspela da ažurira lokalne podatke.`


`Postojeći projekti nisu namerno obrisani.`
```

Technical details go to local logs.


# Catalog Seed Errors

## 46. Seed Failure

If seed data fails but the schema remains usable, the application may continue if custom Material creation still works safely.

Log the failure.

Optionally show non-blocking message:

```
`Početni katalog nije potpuno učitan.`


`Materijale i dalje možeš dodavati ručno.`
```

Do not block all app usage solely because optional seed data failed.


# Unexpected Errors

## 47. Generic Unexpected Error

Use:

```
`Došlo je do greške.`

`Pokušaj ponovo.`
```

Avoid:

- stack traces;

- exception names;

- SQL messages;

- .NET type names.


## 48. Error Logging

Unexpected technical errors should log:

- timestamp;

- operation;

- relevant entity ID;

- exception type;

- stack trace.

Avoid logging unnecessary project content.


# Navigation Errors

## 49. Missing Navigation Entity

If a route references a missing entity:

```
`Podaci više nisu dostupni.`
```

Return to the nearest safe parent screen.

Do not crash.


# Edge Banding Errors

## 50. Edge Assignment Save Failure

If the user selects a band and persistence fails:

```
`Kantovanje nije sačuvano.`

`Pokušaj ponovo.`
```

The visual UI must not permanently show the new assignment unless it was successfully saved.


## 51. Missing Edge Band

If historical data references unavailable/corrupt EdgeBand data:

Fallback:

```
`Nepoznat kant`
```

Allow user to edit and replace it.

Do not assign a different band automatically.


# User Input Parsing

## 52. Decimal Separator

Serbian users may type:

```
`18,5`
```

or potentially:

```
`18.5`
```

The numeric parsing layer should handle reasonable locale input.

Internally store canonical decimal values.

Do not make the user fight locale formatting.


## 53. Whitespace

Trim leading/trailing whitespace for names and codes.

Example:

```
`"  Polica  "`
```

becomes:

```
`"Polica"`
```

Do not alter meaningful internal spaces.


## 54. Numeric Unit Input

Users enter only numeric values.

Do not require:

```
`564 mm`
```

inside the Entry.

The UI already displays:

```
`mm`
```

as unit suffix.


# Validation of Final Parts List

## 55. Final List Inclusion

Only valid Parts should appear as ready manufacturing entries.

A Part missing required manufacturing information must be clearly flagged before external use.


## 56. Incomplete Part

If an incomplete Part is somehow retained as draft state, the final list must mark it:

```
`Nepotpuni podaci`
```

and prevent the user from mistaking it for finalized manufacturing data.

Prefer avoiding persisted incomplete Parts where practical.


## 57. Final Verification

The app does not need a complex “project approved” state.

The user manually reviews the final list.

No automatic claim such as:

```
`Sve mere su sigurno tačne.`
```

is permitted.


# Error Severity

## 58. Inline Validation

Use for:

- missing field;

- invalid number;

- invalid quantity.


## 59. Non-Blocking Notice

Use for:

- optional seed catalog failure;

- inactive historical material.


## 60. Blocking Dialog

Use for:

- destructive confirmation;

- database initialization failure;

- unrecoverable migration problem.

Avoid blocking dialogs for normal form errors.


# Error Codes

## 61. Internal Error Codes

Application Services may use stable technical error codes.

Example:

```
`PROJECT\_NAME\_REQUIRED`

`PART\_LENGTH\_INVALID`

`MATERIAL\_IN\_USE`

`CALCULATION\_RESULT\_INVALID`

`DATABASE\_WRITE\_FAILED`
```

These are internal only.

The UI maps them to Serbian text.


## 62. Do Not Store UI Strings in Domain Logic

Prefer:

```
`ErrorCode = PART\_LENGTH\_INVALID`
```

then UI/resource mapping:

```
`Dužina mora biti veća od 0.`
```

This keeps localization and business logic separated.


# Localization

## 63. Resource-Based Messages

Where practical, validation and error messages should be stored in resource files.

V1:

```
`sr-Latn`
```

Future languages can reuse the same internal error codes.


# Accessibility

## 64. Validation Accessibility

Invalid controls should provide semantic/accessibility information where MAUI allows.

Screen readers should be able to understand that a field is invalid and hear its error message.


# Testing Requirements

## 65. Validation Tests

At minimum test:

1. Empty Project name rejected.

2. Empty Element name rejected.

3. Zero Element dimensions rejected where required.

4. Negative dimensions rejected.

5. Part quantity 0 rejected.

6. Part quantity negative rejected.

7. Part Length 0 rejected.

8. Part Width 0 rejected.

9. Missing Material rejected.

10. Material thickness 0 rejected.

11. EdgeBand thickness invalid rejected.

12. Invalid calculation result rejected.

13. Valid decimal measurements accepted.

14. Manual override still validated.

15. Referenced Material cannot be deleted.

16. Referenced EdgeBand cannot be deleted.

17. Material cannot be removed from Project while Parts use it.

18. Save failure does not falsely update UI state.


## 66. Error Handling Tests

At minimum test:

1. Missing Project route.

2. Missing Part route.

3. Repository save exception.

4. Migration exception.

5. Seed exception.

6. Edge-assignment save exception.

7. Duplicate transaction rollback.

8. Unexpected exception produces safe UI error.

9. No stack trace appears in user-facing UI.


# Non-Negotiable Rules

## 67. Validation Rules

1. Do not save invalid manufacturing dimensions.

2. Do not allow quantity below 1.

3. Do not allow finalized Parts without Materials.

4. Do not silently replace invalid data with defaults.

5. Do not silently repair missing references by guessing.

6. Do not expose technical exception details to the user.

7. Keep errors close to the affected field.

8. Use Serbian user-facing messages.

9. Do not block unusual but valid custom furniture workflows with furniture-type assumptions.

10. Manual values are still subject to basic physical validation.

11. Persistence success must be confirmed before UI claims success.

12. Calculation failure must never produce a fake “best guess” value.


## 68. Success Criterion

Validation and error handling are successful when the user can make mistakes during input without corrupting project data, clearly understand what needs correction, recover from expected failures, and never receive confidently incorrect manufacturing information because the application guessed or silently repaired invalid state.

