# Calculation Engine Foundation — V1

## Current-domain audit

Before this phase, the Part Editor exposed an “internal dimension” helper with three transient text fields: external dimension, first boundary thickness, and second boundary thickness. `PartDimensionCalculationSession` parsed those strings in presentation code and delegated to `IInternalDimensionCalculator`, whose existing formula is `external - first boundary - second boundary`. The ViewModel did not itself subtract values, but it selected a single Length/Width target and copied an explicitly applied helper result into that editor field. Only a later Save could persist the changed field; helper inputs/results had no database columns and did not otherwise affect a Part.

That legacy helper did not read selected Material thickness or any EdgeBand assignment/thickness. Edge-band thickness therefore did not alter Part dimensions. Its subtraction formula exists only in `InternalDimensionCalculator`; no duplicate of that helper formula was found. The Direct preview replaces this production editor path because workshop conversion semantics are unconfirmed. The legacy calculator remains isolated for compatibility but is no longer registered or consumed by production UI.

Structured catalog thickness already existed as decimal `Material.Thickness` and `EdgeBand.Thickness`. Production summaries independently contain valid arithmetic described below; PDF formatting consumes Final Parts List dimensions without modifying their millimetre values.

## Persisted dimension semantics

Current persisted `Part` dimensions are legacy/current workshop dimensions. Their semantic classification as finished or cut dimensions has not yet been migrated.

`parts.length_mm` and `parts.width_mm` retain their existing names, storage, meaning, and consumers. Saving in `Direct` mode persists the entered length and width unchanged. No calculated-dimension columns or snapshots exist.

The calculation vocabulary distinguishes `EnteredDimension`, `FinishedDimension`, and `CutDimension`. The latter two names are future domain concepts only; neither is currently assigned to persisted `Part.Length` or `Part.Width`.

## Architecture

`IPartDimensionCalculationService` and its request/result models live in Core/Application. `PartDimensionCalculationService` is a pure synchronous service with no MAUI, XAML, SQLite, or PDF dependencies.

The request can carry entered length/width, quantity, selected material identity, structured nullable material thickness, structured nullable edge-band thickness by canonical side, and calculation mode. These are decimal millimetres. Nullable thickness supports callers that encounter incomplete historical data without parsing display names.

The result carries entered dimensions, calculated dimensions, mode, `AdjustmentApplied`, and a collection of `DimensionAdjustment` explanations. An adjustment identifies the length/width axis, reason, optional source, and decimal amount. Direct mode returns no adjustments.

## Direct mode

`Direct` is the only implemented production mode:

`calculated length = entered length`

`calculated width = entered width`

Edge assignments, edge-band thickness, material thickness, and quantity do not alter either value. The Part Editor uses this mode for its restrained “Mera” preview and continues saving the user's entered fields. Changing an edge refreshes an open preview but cannot change dimensions.

`FinishedToCut` is reserved as an explicit extension point and is not exposed as a working UI option. If it reaches the service, `UnsupportedPartDimensionCalculationModeException` is thrown. There is no fallback formula.

## Canonical side geometry

`PartEdgeGeometry` is the reusable mapping matching existing production-summary behavior:

- Top / Bottom → `Part.Length`
- Left / Right → `Part.Width`

The production-summary formula still multiplies that side length by quantity. Centralization changes no result; it prevents future calculation code from guessing orientation independently.

## Structured thickness sources

Material thickness comes from `Material.Thickness`, persisted as `materials.thickness_mm` (`decimal`). Edge-band thickness comes from `EdgeBand.Thickness`, persisted as `edge_bands.thickness_mm` (`decimal`). Calculation inputs expose both as nullable decimals for historical/incomplete input safety. No ViewModel or PDF code parses thickness from names such as “Bela 18 mm” or “ABS 0,8”.

## Why deductions are intentionally absent

No edge thickness is added or subtracted. No cutting dimension is inferred. Workshop conventions determine whether entered dimensions are finished or cut dimensions and how machining affects them; those rules must be confirmed with the workshop user before `FinishedToCut` can be implemented. PDF V2, Final Parts List, duplication, material area, and edge-band metre calculations continue to use persisted Part dimensions exactly as before.

## WORKSHOP RULES — NOT YET CONFIRMED

1. Does the user normally enter finished dimensions or cutting dimensions?
2. Is edge-band thickness subtracted from finished dimensions?
3. Which edge sides affect Length?
4. Which edge sides affect Width?
5. Is one band thickness subtracted once or are there machining-specific allowances?
6. Are 0.8 mm and 2 mm bands treated purely by nominal thickness?
7. Are there rounding rules?
8. Are there exceptions by Part type?
9. Are there exceptions by Material?
10. What dimensions must appear on the workshop PDF?

These questions are intentionally unanswered in code.

## Dimension-arithmetic inventory

- `PartDimensionCalculationService`: Direct mode copies entered length/width exactly; it performs no adjustment arithmetic.
- `InternalDimensionCalculator`: pre-existing, now production-detached helper subtracts two explicitly entered boundary thicknesses from an external dimension.
- `ProjectProductionSummaryService`: material area is `Part.Length × Part.Width × Quantity / 1,000,000`; edge metres use the canonical side length `× Quantity / 1,000`. These formulas are unchanged.
- `PdfExportService.FormatDimension`: divides a persisted/final-list dimension by 10 only when the selected display unit is centimetres. It does not calculate workshop dimensions.
- Repositories and `FinalPartsListRepository`: map structured Part dimensions and catalog thickness values to/from SQLite; they do not calculate dimensions.

No calculation using `Material.Thickness` or `EdgeBand.Thickness` to modify `Part.Length` or `Part.Width` was found.
