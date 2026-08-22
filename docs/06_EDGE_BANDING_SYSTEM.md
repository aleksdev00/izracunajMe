# Furniture Cutting Assistant — Edge Banding System

**Document:** `06\_EDGE\_BANDING\_SYSTEM.md`  
**Version:** 1.0  
**Status:** V1 Edge Banding Definition  
**Primary Principle:** Fully manual, visual, per-edge configuration


## 1. Purpose

This document defines the edge banding system used by Furniture Cutting Assistant.

Edge banding is configured on individual Parts.

The system must remain:

- manual;

- visual;

- explicit;

- editable;

- independent from furniture type;

- independent from Part name.

The application must never guess which edges require edge banding in V1.


## 2. Core Principle

Every rectangular Part has four logical edges:

- Top

- Right

- Bottom

- Left

Each edge can independently have:

- no edge band;

- one selected EdgeBand.

Different edges of the same Part may use different edge bands.


## 3. No Automatic Edge Banding

V1 MUST NOT:

- automatically select visible edges;

- recommend edge banding;

- apply edge banding based on Part name;

- apply edge banding based on Element name;

- infer edge banding from furniture category;

- apply default edge banding rules.

The user always decides manually.


## 4. EdgeSide Definition

The domain uses:

```
`enum EdgeSide`

`\{`

`    Top,`

`    Right,`

`    Bottom,`

`    Left`

`\}`
```

This mapping must remain stable in persistence and calculation logic.

UI orientation must never change the stored semantic meaning of an edge.


## 5. Dimension Orientation

For a Part with:

```
`Length = 720 mm`

`Width = 560 mm`
```

the canonical visual representation is:

```
`              TOP`

`            720 mm`


`      ┌────────────────┐`

`      │                │`

`LEFT  │   720 × 560    │  RIGHT`

`560mm │                │  560mm`

`      └────────────────┘`


`             BOTTOM`

`              720 mm`
```

Therefore:

```
`Top    → Length`

`Bottom → Length`

`Left   → Width`

`Right  → Width`
```

This relationship must remain consistent throughout V1.


## 6. Visual Editor

The primary edge-banding interaction must be visual.

Concept:

```
`             GORE`


`      ┌────────────────┐`

`      │                │`

`LEVO  │   720 × 560    │  DESNO`

`      │                │`

`      └────────────────┘`


`             DOLE`
```

All four edges must be directly tappable.

The user must not be forced to manage edge banding through four permanent dropdowns.


## 7. Edge States

Each edge has two primary states:

### Unselected

```
`Bez kanta`
```

Visual appearance:

- neutral line;

- no strong emphasis.

### Selected

```
`Kantovan`
```

Visual appearance:

- clearly emphasized line;

- selected accent state;

- associated edge-band information available.

The exact visual style belongs in the UI specification.


## 8. Tap Behavior

When the user taps an unselected edge:

1. that edge becomes the active edge;

2. an edge-band selector opens;

3. the user chooses an EdgeBand or cancels.

When the user taps a selected edge:

1. the edge becomes active;

2. current EdgeBand is shown;

3. the user may change the EdgeBand;

4. the user may choose `Bez kanta`.


## 9. Edge Band Selector

Recommended interaction:

```
`Bottom Sheet`


`DESNA IVICA`


`Trenutno:`

`ABS Bela 0.8 mm`


`\[ Bez kanta \]`


`Izaberi kant:`

`----------------`

`ABS Bela 0.8 mm`

`ABS Bela 2.0 mm`

`ABS Hrast 0.8 mm`

`...`


`\[ + Dodaj kant ručno \]`
```

The selector should support local search if the catalog becomes large.


## 10. Custom Edge Bands

The user must be able to create a new EdgeBand during the edge-selection workflow.

Required fields:

```
`Naziv`

`Šifra / dekor`

`Tip`

`Debljina`
```

After creation, the new EdgeBand should immediately be available for selection.


## 11. Assignment Model

An edge-band assignment is stored as:

```
`Part`

`+`

`EdgeSide`

`+`

`EdgeBand`
```

Conceptual model:

```
`EdgeBandAssignment`

`\{`

`    Id`

`    PartId`

`    Side`

`    EdgeBandId`

`\}`
```

Absence of an assignment means:

```
`Bez kanta`
```


## 12. Unique Assignment Rule

A Part may have at most one EdgeBandAssignment per EdgeSide.

Valid:

```
`Top    → ABS Bela 0.8`

`Right  → ABS Bela 2.0`

`Bottom → none`

`Left   → none`
```

Invalid:

```
`Top → ABS Bela 0.8`

`Top → ABS Hrast 0.8`
```

Only one EdgeBand may be assigned to one physical edge.


## 13. Independent Edge Materials

Different edges may use different edge bands.

Example:

```
`Top:`

`ABS Bela 0.8 mm`


`Right:`

`ABS Bela 2.0 mm`


`Bottom:`

`Bez kanta`


`Left:`

`Bez kanta`
```

The system must support this without special cases.


## 14. Edge Band Thickness

EdgeBand thickness is metadata of the selected band.

Example:

```
`ABS Bela`

`0.8 mm`
```

or:

```
`ABS Bela`

`2.0 mm`
```

V1 MUST NOT automatically deduct edge-band thickness from Part dimensions.

Any future dimension adjustment based on edge band thickness requires an explicitly validated calculation rule.


## 15. Edge Banding and Part Quantity

One Part record may represent multiple identical physical pieces.

Example:

```
`Part:`

`Stranica`


`Quantity:`

`2`


`Dimensions:`

`720 × 560`


`Right:`

`ABS Bela 0.8`
```

This means the same banding configuration applies to all 2 pieces.

If two otherwise identical pieces require different edge banding, they must be represented as separate Part records.


## 16. Duplicate Part Behavior

When a Part is duplicated, its edge-band configuration should also be duplicated.

Example:

Original:

```
`Stranica`

`720 × 560`

`Right → ABS Bela 0.8`
```

Duplicate:

```
`Stranica kopija`

`720 × 560`

`Right → ABS Bela 0.8`
```

The user may then modify the duplicate independently.


## 17. Edge Banding in Part Summary

A Part card should provide a compact summary.

Example:

```
`Stranica ×2`

`720 × 560 mm`

`K110SM Bela · 18 mm`


`Kant:`

`Desno`
```

If multiple edges are selected:

```
`Kant:`

`Gore, Desno`
```

If different edge bands are used:

```
`Kant:`

`Gore · ABS Bela 0.8`

`Desno · ABS Bela 2.0`
```

The final UI may choose a compact icon-based representation as long as it remains understandable.


## 18. No Edge Banding State

If no edges are assigned:

```
`Bez kanta`
```

This must be displayed explicitly where useful.

Avoid showing an empty or ambiguous edge-banding section.


## 19. Edge Banding in Final Parts List

The final project parts list must preserve edge-band information.

Example:

```
`V1 · Stranica ×2`

`720 × 560 mm`

`K110SM Bela · 18 mm`


`Kant:`

`Desno · ABS Bela 0.8 mm`
```

The user must be able to understand the required banding without reopening the Part editor.


## 20. No Destructive Aggregation

Parts must not be merged in the final list if edge banding differs.

Example:

```
`Part A`

`720 × 560`

`Right edge banded`


`Part B`

`720 × 560`

`Left edge banded`
```

These are NOT equivalent manufacturing parts.

Any future aggregation logic must include edge-band configuration in equality comparison.


## 21. Edge Band Equality

Two Parts may only be considered equivalent for future aggregation if all relevant manufacturing properties match, including:

- dimensions;

- material;

- quantity semantics;

- Top assignment;

- Right assignment;

- Bottom assignment;

- Left assignment.

Edge band assignments are part of Part identity from a manufacturing perspective.


## 22. Dimension Change Behavior

Changing Part dimensions does not automatically remove edge assignments.

Example:

```
`Before:`

`720 × 560`

`Right → ABS Bela`


`After:`

`700 × 560`

`Right → ABS Bela`
```

The semantic meaning remains:

```
`Right edge is banded.`
```

No assignment should be lost simply because dimensions changed.


## 23. Swapping Length and Width

If the application offers a future:

```
`Swap dimensions`
```

operation, edge mapping must be handled explicitly.

Example:

```
`720 × 560`
```

becomes:

```
`560 × 720`
```

A simple numeric swap must not accidentally reinterpret edge assignments.

For V1, if such a feature is not necessary, do not implement it.

This avoids orientation ambiguity.


## 24. Part Rotation

V1 does not require rotating the visual board.

The canonical visual orientation should remain stable:

```
`Length → horizontal`

`Width  → vertical`
```

This reduces user confusion and implementation complexity.

If rotation is added later, it must be a view-only concern unless the user explicitly changes dimension semantics.


## 25. Visual Selection Target

Each edge must have a touch target larger than the visible line.

The user should not need pixel-perfect taps.

Recommended concept:

```
`Visible edge line`

`+`

`expanded invisible touch region`
```

This is especially important for workshop use.


## 26. Selected Edge Feedback

When an edge is selected in the editor, the user should immediately see:

- which edge is active;

- whether it has an EdgeBand;

- which EdgeBand is assigned.

Avoid relying on color alone.

Include textual or icon feedback.


## 27. Accessibility

Edge selection must not rely exclusively on subtle color differences.

Use combinations of:

- line weight;

- labels;

- check indicators;

- icons;

- text summary.

This also improves usability in bright workshop environments.


## 28. Edge Labels

Serbian V1 labels:

```
`Gore`

`Desno`

`Dole`

`Levo`
```

Avoid abbreviations in the editor unless space requires them.

Final summary may use shorter forms if clearly understandable.


## 29. Undo / Removal

The user must be able to remove a band assignment quickly.

Preferred action:

```
`Bez kanta`
```

inside the selector.

No destructive confirmation is needed for removing a single edge-band assignment.

It should be immediately reversible by selecting a band again.


## 30. Edge Band Catalog Lifecycle

If an EdgeBand becomes inactive:

- existing assignments remain valid;

- existing Parts continue displaying it;

- it is hidden from normal new selection;

- it may be reactivated.

Hard deletion is not allowed while referenced.


## 31. Missing EdgeBand Record

The persistence layer must prevent dangling EdgeBand references.

If data corruption or migration issues occur, the UI should not crash.

Fallback display may be:

```
`Nepoznat kant`
```

with a repair/edit path.

This is defensive behavior, not expected normal workflow.


## 32. No Supplier Dependency

EdgeBand selection must operate entirely from the local catalog.

No screen may require internet access to configure kantovanje.

Artinvest or another supplier may provide seed data, but that data is already local at runtime.


## 33. Edge Banding and Autosave

Edge changes should autosave immediately.

Workflow:

```
`Tap edge`

`    ↓`

`Select EdgeBand`

`    ↓`

`Assignment persisted`

`    ↓`

`Visual state updates`
```

The user should not need to press a global Save button after every edge change.


## 34. Error Handling

If saving an edge assignment fails:

- do not pretend it was saved;

- show a clear Serbian error;

- preserve the user's current editing context where possible.

Example:

```
`Kantovanje nije sačuvano.`

`Pokušaj ponovo.`
```


## 35. Validation

An EdgeBandAssignment is valid only if:

- Part exists;

- EdgeSide is valid;

- EdgeBand exists;

- no second assignment exists for the same Part + EdgeSide.


## 36. Future Total Edge Length

The model should support future calculation of total required edge-band length.

Example:

```
`Part:`

`720 × 560`


`Quantity:`

`2`


`Right edge:`

`560 mm`


`Total:`

`2 × 560 = 1120 mm`
```

If Top is also banded:

```
`2 × 720 = 1440 mm`
```

Combined:

```
`2560 mm`

`= 2.56 m`
```

This is NOT required in V1.

The current model naturally enables it later.


## 37. Future Waste Factor

Future versions may optionally add:

```
`Edge band waste percentage`
```

or:

```
`Additional reserve`
```

This is outside V1.

Do not add it now.


## 38. Future Edge Band Presets

Future templates may predefine edge banding.

However, V1 itself contains no automatic edge-band recommendations.

If template-defined edge banding is introduced later, it must remain manually editable after template application.


## 39. No Part-Name Logic

Prohibited:

```
`if (part.Name == "Front")`

`\{`

`    ApplyEdgeBandToAllSides();`

`\}`
```

Also prohibited:

```
`if (part.Name == "Stranica")`

`\{`

`    ApplyRightEdge();`

`\}`
```

Edge banding is user-controlled data.


## 40. No Furniture-Type Logic

Prohibited:

```
`if (element.Type == KitchenWall)`

`\{`

`    ApplyKitchenBanding();`

`\}`
```

The core system contains no required furniture types.


## 41. Required V1 Edge Banding Capabilities

V1 is not complete unless the user can:

1. open a Part;

2. see a visual rectangular board;

3. identify all four edges;

4. tap any edge;

5. assign an EdgeBand;

6. remove an assignment;

7. use different EdgeBands on different edges;

8. see selected edges visually;

9. see a textual edge summary;

10. save assignments locally;

11. reopen the project and retain all edge data;

12. modify edge assignments at any time.


## 42. Test Requirements

At minimum, tests must verify:

```
`Part with no edges`

`Part with one edge`

`Part with all four edges`

`Different band on every edge`

`Replacing an EdgeBand`

`Removing an assignment`

`Duplicating a Part with assignments`

`Deleting a Part removes assignments`

`Inactive EdgeBand remains visible on existing Part`

`Duplicate Part + Side assignment is rejected`
```

Detailed testing strategy is defined later.


## 43. V1 UX Principle

The user should be able to understand kantovanje without reading instructions.

The intended interaction is:

```
`See board`

`    ↓`

`Tap physical-looking edge`

`    ↓`

`Choose kant`

`    ↓`

`See edge become selected`
```

If the user has to understand an abstract form before using the feature, the design is too complicated.


## 44. Edge Banding System Principle

Edge banding is manufacturing data, not decoration.

It must therefore be:

**explicit → persistent → editable → visible in the final list.**

