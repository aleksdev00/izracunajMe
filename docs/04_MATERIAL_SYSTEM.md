# Furniture Cutting Assistant — Material System

**Document:** `04\_MATERIAL\_SYSTEM.md`  
**Version:** 1.0  
**Status:** V1 Material Architecture  
**Primary Supplier Reference:** Artinvest  
**Runtime Requirement:** Supplier-independent / offline-first


## 1. Purpose

This document defines how materials are represented, selected, stored, and used in Furniture Cutting Assistant.

The material system must support real furniture manufacturing workflows without making the application dependent on one supplier or one fixed material type.

The system must remain generic enough to support:

- chipboard;

- worktops;

- HDF / hardboard;

- MDF;

- other sheet materials;

- edge bands.


## 2. Core Principle

The application must never assume:

- all furniture is made from white chipboard;

- all chipboard is 18 mm;

- all projects use one decor;

- one project uses only one material;

- all suppliers use the same product names or codes.

Materials are explicit domain objects.


## 3. Material Entity

A Material represents a sheet or panel material used to manufacture one or more Parts.

Conceptual model:

```
`Material`

`\{`

`    Id`

`    Name`

`    Code`

`    Type`

`    Thickness`

`    Manufacturer`

`    Supplier`

`    IsCustom`

`    IsActive`

`    CreatedAt`

`    UpdatedAt`

`\}`
```


## 4. Required Material Fields

V1 requires:

- `Name`

- `Type`

- `Thickness`

Strongly recommended:

- `Code`

Optional:

- `Manufacturer`

- `Supplier`

Example:

```
`Name: Bela`

`Code: K110SM`

`Type: Iverica`

`Thickness: 18 mm`

`Supplier: Artinvest`
```


## 5. Material Types

V1 must support at least:

```
`enum MaterialType`

`\{`

`    Chipboard,`

`    Worktop,`

`    HdfHardboard,`

`    Mdf,`

`    Other`

`\}`
```

Serbian UI labels:

```
`Iverica`

`Radna ploča`

`HDF / Lesonit`

`MDF`

`Ostalo`
```

The enum controls classification only.

It must not contain hidden woodworking rules.


## 6. Chipboard

Chipboard is expected to be the most commonly used material in the primary V1 workflow.

The application must support:

- multiple chipboard thicknesses;

- multiple decors;

- multiple manufacturers;

- multiple supplier codes.

18 mm may be used as a convenient default during manual creation, but must remain editable.

Valid examples may include:

```
`Iverica · 18 mm`

`Iverica · 16 mm`

`Iverica · 25 mm`
```

The architecture must not require code changes when another thickness is used.


## 7. Decor / Product Code

Materials may be identified through a decor or product code.

Examples:

```
`K110SM`

`K545RW`

`U999`

`Custom Oak 01`
```

The system must treat this as user-readable metadata, not as the primary database identity.

Two materials may theoretically have similar visible names but different IDs.


## 8. Material Display Name

Recommended UI representation:

```
`K110SM Bela`

`Iverica · 18 mm`
```

If no code exists:

```
`Hrast po izboru`

`Iverica · 18 mm`
```

The UI should prioritize:

1. recognizable code/decor;

2. material name;

3. type;

4. thickness.


## 9. Worktops

Worktops must be represented as their own Material type.

Do not model a worktop simply as "thick chipboard".

Example:

```
`Name: Concrete Grey`

`Code: 12345`

`Type: Radna ploča`

`Thickness: 38 mm`
```

A Worktop is still assignable to a normal Part.

No special Part entity is required.


## 10. HDF / Hardboard / Lesonit

Back panels commonly use thin board materials such as HDF or hardboard/lesonit.

V1 groups these under:

```
`HDF / Lesonit`
```

Example:

```
`Beli HDF`

`HDF / Lesonit · 3 mm`
```

This material behaves like any other Material.

The application must not automatically assign it to every element.


## 11. MDF

MDF must be supported even if it is not part of the primary initial workflow.

Example:

```
`MDF Bela`

`MDF · 18 mm`
```

This avoids future schema changes when MDF becomes relevant.


## 12. Other Material Type

`Other` exists as an escape hatch.

It allows future or unusual sheet materials to be used without requiring an application update.

Examples may include:

- plywood;

- compact board;

- acrylic panel;

- custom panel.

The user can provide a meaningful custom name.


## 13. Global Material Catalog

The application should maintain a local reusable material catalog.

The catalog is separate from individual Projects.

This allows one Material to be reused across multiple Projects without duplication.

Conceptually:

```
`Global Material Catalog`

`    ├── K110SM Bela`

`    ├── Hrast dekor`

`    ├── Beli HDF`

`    └── Custom materials`
```


## 14. Project Materials

A Project references a subset of materials from the global catalog.

Example:

```
`Project: Kuhinja Petrović`


`Materials:`

`- K110SM Bela · 18 mm`

`- Hrast dekor · 18 mm`

`- Beli HDF · 3 mm`

`- Radna ploča Concrete · 38 mm`
```

This keeps the Part material picker focused on materials relevant to the current project.


## 15. Adding a Material to a Project

The user should be able to:

1. open Project Materials;

2. search the local catalog;

3. select one or more materials;

4. add them to the project.

The user must also be able to create a new custom material without leaving the workflow.


## 16. Custom Material Creation

V1 requires manual custom material creation.

Required inputs:

```
`Naziv`

`Šifra / dekor`

`Tip`

`Debljina (mm)`
```

Optional:

```
`Proizvođač`

`Dobavljač`
```

Default values should never prevent saving a valid unusual material.


## 17. Material Editing

A custom Material may be edited.

Built-in/catalog-imported materials may also be editable if implementation remains simple.

However, editing a Material referenced by existing Parts must be treated carefully.

If a global material definition is changed, all Parts referencing it may effectively display the updated data.

This is acceptable only if the behavior is explicit and intentional.

For V1, prefer editing obvious metadata and avoid complex historical versioning.


## 18. Material Deletion / Deactivation

A Material referenced by active Parts must not be hard-deleted without dependency resolution.

Preferred behavior:

```
`IsActive = false`
```

Inactive materials:

- remain visible on existing Parts;

- are hidden from normal new-material selection;

- can be reactivated if needed.

This prevents historical projects from breaking.


## 19. Supplier Independence

Artinvest may be used as the starting reference catalog for the primary user.

However:

> Supplier data is seed data, not a runtime dependency.

The application must not require:

- internet access;

- Artinvest website availability;

- live web scraping;

- supplier API access;

- supplier authentication.

The application must function completely offline.


## 20. Artinvest Seed Catalog

If V1 includes preloaded supplier materials, they should be imported into a local seed dataset.

Possible fields:

```
`Name`

`Code`

`Type`

`Thickness`

`Manufacturer`

`Supplier = Artinvest`
```

The seed catalog should be treated as normal local Material records.

No special domain logic should depend on:

```
`Supplier == "Artinvest"`
```


## 21. Catalog Size Strategy

V1 must not attempt to perfectly replicate the entire supplier catalog if that delays the core application.

Recommended priority:

1. common chipboard materials;

2. common worktops;

3. common HDF/hardboard;

4. commonly used edge bands;

5. manual custom material support.

Manual material creation guarantees that missing catalog entries do not block work.


## 22. Search

The material picker should support local search.

Search should match:

- name;

- code;

- decor;

- optionally manufacturer.

Example query:

```
`K110`
```

may return:

```
`K110SM Bela`
```

Search must work offline.


## 23. Filtering

Recommended V1 filters:

```
`Sve`

`Iverica`

`Radna ploča`

`HDF / Lesonit`

`MDF`

`Ostalo`
```

Filtering is a UI concern and must not change underlying catalog behavior.


## 24. Material Assignment to Parts

Every Part references one Material.

Example:

```
`Part: Stranica`

`720 × 560 mm`

`Material: K110SM Bela · 18 mm`
```

Different Parts within one Furniture Element may use different Materials.

Example:

```
`Body parts → Bela 18 mm`

`Fronts → Hrast 18 mm`

`Back → Beli HDF 3 mm`
```

No element-level material assignment may prevent part-level overrides.


## 25. Optional Element Default Material

A future or simple V1 convenience may allow an Element to define a preferred/default material.

Example:

```
`Element default material:`

`K110SM Bela · 18 mm`
```

New Parts could preselect this material.

However:

- this must remain optional;

- each Part must remain independently editable;

- this must never lock Parts to one material.

If implementation complicates V1, defer this feature.


## 26. Material Thickness and Calculations

Calculation logic must use the thickness of the actual selected Material or an explicit calculation input.

Never use:

```
`const decimal BoardThickness = 18;`
```

Instead:

```
`Selected material thickness = 18 mm`
```

or another explicitly supplied value.

This is required for future calculations such as internal dimensions.


## 27. Thickness Precision

Store thickness as numeric millimeters.

Recommended:

```
`decimal Thickness`
```

This allows values such as:

```
`0.8 mm`

`2.0 mm`

`3 mm`

`18 mm`

`38 mm`
```

without schema changes.


## 28. Material Thumbnails

Material/decor thumbnails are OPTIONAL for V1.

If used:

- they are visual aids only;

- missing images must not break the catalog;

- the Material identity must never depend on the image.

Text-based material selection must remain fully functional.


# Edge Bands

## 29. Edge Bands Are Separate from Materials

Edge bands must not be stored as normal sheet Materials.

They are a separate domain concept:

```
`Material`

`vs.`

`EdgeBand`
```

This distinction must remain clear in code and UI.


## 30. EdgeBand Entity

Conceptual model:

```
`EdgeBand`

`\{`

`    Id`

`    Name`

`    Code`

`    Type`

`    Thickness`

`    Manufacturer`

`    Supplier`

`    IsCustom`

`    IsActive`

`    CreatedAt`

`    UpdatedAt`

`\}`
```


## 31. Edge Band Types

V1 may support:

```
`enum EdgeBandType`

`\{`

`    Abs,`

`    Pvc,`

`    Melamine,`

`    Veneer,`

`    Other`

`\}`
```

Serbian display examples:

```
`ABS`

`PVC`

`Melaminski`

`Furnirski`

`Ostalo`
```

If exact classification is not useful to the primary user, the UI may keep this secondary.


## 32. Edge Band Examples

Example:

```
`ABS K110SM Bela`

`0.8 mm`
```

Another:

```
`ABS Hrast`

`2 mm`
```

Thickness is part of the edge band definition.


## 33. Edge Band Catalog

Edge bands use a reusable local catalog similar to Materials.

The catalog may contain:

- supplier-seeded entries;

- manually created custom entries.

The application must support offline search.


## 34. Custom Edge Band

The user must be able to create a custom edge band.

Required fields:

```
`Naziv`

`Šifra / dekor`

`Tip`

`Debljina`
```

This prevents catalog incompleteness from blocking edge-band configuration.


## 35. Edge Band Assignment

Edge bands are assigned at:

```
`Part + EdgeSide`
```

Example:

```
`Part: Stranica`


`Top: No edge`

`Right: ABS Hrast 0.8`

`Bottom: No edge`

`Left: ABS Hrast 2.0`
```

Different edges may use different edge bands.


## 36. No Automatic Edge Banding

V1 MUST NOT:

- infer visible edges;

- suggest edge bands automatically;

- auto-apply edge banding based on part name;

- auto-apply edge banding based on furniture type.

The craftsman chooses manually through the visual editor.


## 37. Edge Band Quantity Calculation

Future versions may calculate the total length of required edge band.

Example:

```
`2 parts`

`each with one 720 mm banded edge`


`Total:`

`1440 mm = 1.44 m`
```

The domain model should not prevent this.

However, total edge-band consumption is not required for V1.


# Data Quality and Safety

## 38. Duplicate Materials

V1 should tolerate duplicate or near-duplicate catalog entries if necessary.

Do not implement overly aggressive automatic merging.

Example:

```
`K110SM Bela`

`K110 SM Bela`
```

may represent accidental duplicates, but automated merging could corrupt data.

Manual cleanup can be added later.


## 39. Missing Supplier Data

Supplier-specific fields must be optional.

A valid custom material may contain only:

```
`Name`

`Type`

`Thickness`
```

Supplier information must never be required for application functionality.


## 40. Historical Stability

Existing Parts should remain understandable even if a catalog entry becomes inactive.

At minimum:

- referenced Material remains accessible;

- referenced EdgeBand remains accessible;

- project display does not show broken IDs.

Hard deletion of referenced catalog data is prohibited.


## 41. Data Import Future-Proofing

Future versions may import catalogs from:

- JSON;

- CSV;

- supplier API;

- remote database.

Imported entries must ultimately become normal local `Material` or `EdgeBand` domain objects.

The rest of the application must not need to know how they were imported.


## 42. Anti-Patterns

Prohibited:

```
`if (material.Name.Contains("Bela"))`

`\{`

`    thickness = 18;`

`\}`
```

Prohibited:

```
`if (supplier == "Artinvest")`

`\{`

`    // special Part behavior`

`\}`
```

Prohibited:

```
`enum Material`

`\{`

`    White18mm,`

`    Oak18mm`

`\}`
```

Decor/products are data, not code.

Prohibited:

```
`Part.MaterialName = "K110SM"`
```

as the only relationship.

Parts should reference stable Material IDs.


## 43. V1 Material Workflow

Expected workflow:

```
`Open Project`

`    ↓`

`Materials`

`    ↓`

`Search local catalog`

`    ↓`

`Add selected materials`

`        OR`

`Create custom material`

`    ↓`

`Create/Edit Part`

`    ↓`

`Select project material`

`    ↓`

`Save automatically`
```

For edge bands:

```
`Edit Part`

`    ↓`

`Visual edge selector`

`    ↓`

`Tap edge`

`    ↓`

`Search/select EdgeBand`

`        OR`

`Create custom EdgeBand`

`    ↓`

`Assignment saved`
```


## 44. V1 Required Material Capabilities

V1 is not complete unless it supports:

1. reusable local Material catalog;

2. project-specific material selection;

3. chipboard;

4. worktops;

5. HDF / hardboard;

6. MDF;

7. custom/other material;

8. arbitrary material thickness;

9. codes/decors;

10. custom materials;

11. assigning one material per Part;

12. multiple materials within the same element/project;

13. reusable EdgeBand catalog;

14. custom EdgeBands;

15. edge-band thickness;

16. different EdgeBands on different Part edges;

17. safe handling of referenced catalog entries;

18. fully offline operation.


## 45. Material System Principle

When material data is incomplete, prefer:

**manual user control**

over:

**hidden assumptions or blocked workflows**.

The catalog exists to accelerate material selection, not to define which materials the craftsman is allowed to use.

