# Furniture Cutting Assistant — Domain Model

**Document:** `03\_DOMAIN\_MODEL.md`  
**Version:** 1.0  
**Status:** Core Domain Definition  
**Platform Context:** .NET MAUI / C\#  
**Persistence:** Not defined here  
**Primary Goal:** Define business concepts independently from UI and storage


## 1. Purpose

This document defines the core domain model of Furniture Cutting Assistant.

The domain model must remain independent from:

- MAUI pages;

- SQLite tables;

- supplier APIs;

- UI controls;

- future AI features;

- future cloud infrastructure.

The purpose is to ensure that the application can evolve without rewriting its core concepts.


## 2. Core Domain Hierarchy

The application is based on the following hierarchy:

```
`Project`

`    ├── ProjectMaterial`

`    └── FurnitureElement`

`            └── Part`

`                    └── EdgeBandAssignment`
```

Separate reusable catalogs contain:

```
`Material`

`EdgeBand`
```

Future versions may also introduce:

```
`Template`

`CalculationRule`

`PartFormula`

`SupplierCatalogEntry`
```

These future concepts must not be required by V1.


## 3. Project

A `Project` represents one complete furniture job.

Examples:

- Kuhinja Petrović

- Garderober Jovanović

- Nameštaj za hodnik

- Kuhinja kod Marka

- Radni sto

A Project does not define furniture type.

It is only a container for related work.

### Project responsibilities

A Project:

- has a user-defined name;

- may have an optional note;

- contains Furniture Elements;

- references Materials used in the project;

- owns project-level metadata;

- provides the source for the final consolidated parts list.

### Conceptual model

```
`Project`

`\{`

`    Id`

`    Name`

`    Note`

`    CreatedAt`

`    UpdatedAt`

`    Elements`

`    Materials`

`\}`
```

### Rules

- `Name` is required.

- A Project may contain zero or more Furniture Elements.

- A Project may use zero or more Materials.

- Deleting a Project deletes its contained Furniture Elements and Parts.

- Deleting a Project must not delete reusable global Material or EdgeBand catalog entries.


## 4. FurnitureElement

A `FurnitureElement` represents one logical section or construction inside a Project.

Examples:

```
`V1`

`D1`

`Ostrvo`

`Element kod prozora`

`Leva polica`

`Visoki element`
```

These examples have no architectural meaning.

The element is generic.

### FurnitureElement responsibilities

A FurnitureElement:

- belongs to exactly one Project;

- has a user-defined name;

- may have overall dimensions;

- contains Parts;

- may contain optional notes;

- may later contain calculation metadata or template references.

### Conceptual model

```
`FurnitureElement`

`\{`

`    Id`

`    ProjectId`

`    Name`

`    Width`

`    Height`

`    Depth`

`    Note`

`    CreatedAt`

`    UpdatedAt`

`    Parts`

`\}`
```

### Rules

- `Name` is required.

- Width, Height, and Depth are represented in millimeters.

- Dimensions may provide context even if Parts are manually entered.

- Changing element dimensions must never silently overwrite manually edited Parts.

- A FurnitureElement may contain zero or more Parts.

- A FurnitureElement must not require a predefined furniture category.


## 5. Measurement Representation

All primary physical dimensions are represented in millimeters.

Conceptually:

```
`decimal Width;`

`decimal Height;`

`decimal Depth;`

`decimal Length;`

`decimal Thickness;`
```

Using decimal values keeps the model extensible if non-integer measurements are ever required.

UI may display whole millimeters by default.

### Rules

Physical dimensions:

- must not be negative;

- normally must be greater than zero;

- should not depend on locale-specific unit conversions internally.

V1 should use millimeters as the canonical internal unit.


## 6. Part

A `Part` represents one physical rectangular piece required for manufacturing.

Examples:

- Stranica

- Polica

- Dno

- Ojačanje

- Front

- Poleđina

- Prečka

- Custom user-defined piece

The Part is the central manufacturing concept of the application.

### Part responsibilities

A Part:

- belongs to exactly one FurnitureElement;

- has a user-defined name;

- has quantity;

- has length and width;

- references one Material;

- contains independent edge-band assignments;

- may contain optional notes;

- may contain information about whether its values were entered manually or generated.

### Conceptual model

```
`Part`

`\{`

`    Id`

`    FurnitureElementId`


`    Name`

`    Quantity`


`    Length`

`    Width`


`    MaterialId`


`    Note`


`    ValueOrigin`

`    IsManuallyModified`


`    EdgeBanding`


`    CreatedAt`

`    UpdatedAt`

`\}`
```

### Rules

- Name is required.

- Quantity must be greater than zero.

- Length must be greater than zero.

- Width must be greater than zero.

- A Part should reference a valid Material.

- A Part remains editable regardless of how it was created.

- Deleting a Part must remove its EdgeBandAssignments.

- Part names must not control business behavior.

For example:

```
`Name == "Polica"`
```

must never be used as the only trigger for calculation logic.


## 7. Value Origin

The domain should preserve the origin of Part values to support future automation safely.

Suggested concept:

```
`enum PartValueOrigin`

`\{`

`    Manual,`

`    Calculated,`

`    Template,`

`    Imported`

`\}`
```

V1 may primarily use:

```
`Manual`
```

but storing the concept now prevents future schema and architecture dead-ends.

### Why this matters

Future versions may create Parts through:

- user input;

- calculation rules;

- reusable templates;

- AI;

- import.

The rest of the application should not care how the Part was created.


## 8. Manual Modification State

A generated Part may later be manually modified.

The domain should be able to represent this.

Conceptually:

```
`bool IsManuallyModified;`
```

Example:

1. Application calculates a shelf as `564 × 280`.

2. User changes it to `562 × 275`.

3. `ValueOrigin` remains `Calculated`.

4. `IsManuallyModified = true`.

This allows future recalculation logic to protect user changes.

V1 must never silently replace manually modified values.


## 9. Material

A `Material` represents the sheet or panel material from which a Part is manufactured.

Examples:

- chipboard;

- MDF;

- HDF;

- hardboard;

- worktop;

- other board material.

### Conceptual model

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

### Required fields

V1 requires:

- Name

- Type

- Thickness

Code/decor may be optional but should be strongly supported.

### Suggested type enum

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

The Serbian UI may display:

```
`Iverica`

`Radna ploča`

`HDF / Lesonit`

`MDF`

`Ostalo`
```

### Rules

- Material thickness is not globally fixed.

- 18 mm may be a UI convenience default for some new chipboard entries.

- Material must remain supplier-independent.

- A custom material must behave exactly like a built-in catalog material.


## 10. ProjectMaterial

A `ProjectMaterial` associates a reusable Material with a Project.

The separation prevents duplication of the full material definition for every project.

Conceptually:

```
`ProjectMaterial`

`\{`

`    ProjectId`

`    MaterialId`


`    Alias`

`    SortOrder`

`\}`
```

`Alias` is optional.

Example:

A material named:

```
`K110SM Bela`
```

could optionally be displayed inside one project as:

```
`Korpus`
```

This is optional and should not complicate V1 if unnecessary.

### Rules

- A project may reference many materials.

- One material may appear in many projects.

- Removing a ProjectMaterial association must not delete the global Material.

- The system should prevent removing a material from a project if active Parts still depend on it, unless those dependencies are resolved.


## 11. EdgeBand

An `EdgeBand` represents one reusable edge-banding material.

Examples:

- ABS White 0.8 mm

- ABS Oak 2 mm

- PVC decor

- custom edge material

### Conceptual model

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

### Suggested type representation

V1 does not require an overly complex enum.

Possible values:

```
`ABS`

`PVC`

`Melamine`

`Veneer`

`Other`
```

The user must also be able to create custom entries.


## 12. EdgeSide

Every rectangular Part has exactly four logical edges.

```
`enum EdgeSide`

`\{`

`    Top,`

`    Right,`

`    Bottom,`

`    Left`

`\}`
```

This enum must remain independent of device orientation or visual rotation.

The UI may visually rotate the board, but the stored domain mapping must remain deterministic.


## 13. EdgeBandAssignment

An `EdgeBandAssignment` represents edge banding on one specific edge of one Part.

Conceptually:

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

This is preferable to creating fake `NoEdgeBand` catalog records.

### Rules

A Part:

- may have zero assignments;

- may have one assignment;

- may have up to four assignments.

There must be no more than one active EdgeBandAssignment for a given:

```
`Part + Side`
```

Different sides may use different EdgeBands.


## 14. Edge Orientation

Length and Width must have a deterministic relation to edge names.

For domain purposes:

```
`Top and Bottom correspond to Length.`

`Left and Right correspond to Width.`
```

The UI specification may choose a different visual arrangement if needed, but persistence and calculation logic must use one consistent mapping.

This mapping must be documented and tested.


## 15. Fronts and Doors

V1 does not require a special `Front` entity.

A front or door is represented as a normal Part.

This avoids unnecessary specialization.

Example:

```
`Part`

`Name: Front levo`

`Quantity: 1`

`Length: 696`

`Width: 297`

`Material: Oak 18 mm`
```

If future calculation logic requires additional metadata such as Luft, it should be added through extensible calculation metadata or a dedicated configuration object rather than creating an entirely separate manufacturing hierarchy.


## 16. Luft

`Luft` represents spacing used by certain calculation rules.

Luft is not universally required for every Part.

The domain must therefore avoid placing a mandatory `Luft` property on all Parts.

Future approaches may include:

```
`FrontCalculationSettings`

`\{`

`    HorizontalLuft`

`    VerticalLuft`

`    BetweenFrontsLuft`

`\}`
```

or generic calculation parameters.

Exact implementation is deferred until calculation rules are validated.

V1 may store manually entered final front dimensions without requiring automatic Luft calculation.


## 17. Back Panels

A back panel is a normal Part with a suitable Material.

Example:

```
`Name: Poleđina`

`Material: Beli HDF 3 mm`
```

No special domain entity is required.

This keeps the model generic.


## 18. Reinforcement Parts

An reinforcement board is also a normal Part.

Example:

```
`Name: Ojačanje`

`Length: 564`

`Width: 100`
```

The application may later calculate this automatically.

V1 must not assume that every FurnitureElement requires reinforcement.


## 19. Calculation Metadata

Calculation logic must not be embedded directly inside domain entities.

Avoid:

```
`part.CalculateWidth();`

`element.GenerateKitchenParts();`
```

Instead, calculations should later be implemented by dedicated services/rules.

Possible future concepts:

```
`CalculationRule`

`PartCalculationDefinition`

`FurnitureCalculationService`
```

Domain entities primarily represent state.

Business calculation services operate on that state.


## 20. Template Compatibility

Future templates may contain definitions for Parts.

Conceptually:

```
`ElementTemplate`

`    └── TemplatePartDefinition`
```

Applying a template creates normal FurnitureElement and Part objects.

After creation, those objects must behave exactly like manually created objects.

The Project must not depend on the template remaining available.

This allows a user to:

1. create element from template;

2. modify it completely;

3. delete the original template later;

4. retain the project without damage.


## 21. Final Parts List

The final project parts list should NOT be stored as a separate duplicated dataset.

It should be derived from the current Project hierarchy.

Conceptually:

```
`Project`

`    ↓`

`Elements`

`    ↓`

`Parts`

`    ↓`

`Final Parts List View`
```

This avoids synchronization bugs.

If a Part changes, the final list automatically reflects the current state.


## 22. Aggregation

The final list may later support aggregation.

Example:

```
`Element A:`

`2 × Stranica 720 × 560`


`Element B:`

`2 × Stranica 720 × 560`
```

A future view may optionally display:

```
`4 × Stranica 720 × 560`
```

when material and edge banding are identical.

However, V1 should preserve traceability to the source FurnitureElement.

Aggregation is a presentation concern, not a destructive domain transformation.


## 23. Identity

All primary domain objects should use stable unique identifiers.

Recommended approach:

```
`Guid`
```

for:

- Project;

- FurnitureElement;

- Part;

- Material;

- EdgeBand;

- EdgeBandAssignment.

Advantages include:

- independence from SQLite row numbers;

- future import/export compatibility;

- easier future synchronization;

- easier cloning and templates.

Database implementation details remain defined in later documents.


## 24. Timestamps

Core mutable entities should track:

```
`CreatedAt`

`UpdatedAt`
```

Recommended storage semantics:

```
`UTC internally`
```

UI converts timestamps to local time.

This is future-safe even though V1 is local-only.


## 25. Deletion Strategy

V1 does not require complex soft deletion for project-owned entities.

Suggested behavior:

### Project

Permanent local delete after confirmation.

### FurnitureElement

Permanent local delete after confirmation if it contains Parts.

### Part

Permanent local delete with confirmation or short undo UX.

### Material

Must not be permanently removed if referenced by active Parts.

### EdgeBand

Must not be permanently removed if referenced by existing EdgeBandAssignments unless references are resolved.

Catalog entries may use:

```
`IsActive`
```

to hide unused entries without breaking historical projects.


## 26. Domain Validation

Domain-level validation rules include:

### Project

- name must not be empty.

### FurnitureElement

- name must not be empty;

- dimensions must not be negative.

### Part

- name required;

- quantity \> 0;

- length \> 0;

- width \> 0;

- valid material required.

### Material

- name required;

- type required;

- thickness \> 0.

### EdgeBand

- name required;

- thickness must not be negative.

### EdgeBandAssignment

- valid Part;

- valid EdgeSide;

- valid EdgeBand;

- no duplicate assignment for same Part + Side.

UI validation may provide more user-friendly messages, but invalid domain state must not be silently accepted.


## 27. Domain Independence Rules

Core domain classes MUST NOT:

- inherit from MAUI page/view classes;

- depend on SQLite attributes unless isolated persistence models are intentionally chosen later;

- reference UI controls;

- perform navigation;

- call supplier websites;

- make HTTP requests;

- access device storage directly;

- contain Artinvest-specific business logic;

- contain hardcoded furniture categories;

- depend on AI services.


## 28. Extensibility Rules

When adding future features, prefer adding new capabilities around the existing core instead of changing the meaning of existing entities.

Examples:

### AI

AI should output or populate:

```
`FurnitureElement`

`Part`
```

not introduce a separate incompatible AI furniture model.

### Templates

Templates create:

```
`FurnitureElement`

`Part`
```

### AR measurement

AR updates:

```
`Width`

`Height`

`Depth`
```

or Part dimensions.

### Cloud sync

Cloud sync synchronizes existing domain objects.

### Supplier integration

Supplier integration consumes the final Parts information.


## 29. Anti-Patterns

The following implementations are prohibited:

```
`class KitchenCabinet : FurnitureElement`

`class ShoeCabinet : FurnitureElement`

`class Wardrobe : FurnitureElement`
```

unless a future explicit requirement proves inheritance necessary.

Do not create furniture-type inheritance for V1.

Also prohibited:

```
`if (part.Name == "Polica")`

`\{`

`    // business logic`

`\}`
```

Part names are user-facing labels.

Do not encode behavior through Serbian names.

Also prohibited:

```
`const decimal BOARD\_THICKNESS = 18;`
```

Material thickness comes from Material or validated calculation configuration.

Also prohibited:

```
`const string DEFAULT\_SUPPLIER = "Artinvest";`
```

The domain remains supplier-independent.


## 30. Domain Model Summary

The V1 domain consists primarily of:

```
`Project`

`│`

`├── ProjectMaterial ────── Material`

`│`

`└── FurnitureElement`

`        │`

`        └── Part`

`              │`

`              └── EdgeBandAssignment ────── EdgeBand`
```

This model provides enough structure for V1 while preserving future support for:

- calculation engines;

- templates;

- AI;

- AR;

- import/export;

- supplier integrations;

- cloud synchronization;

- multi-user versions.


## 31. Core Domain Principle

When considering a new feature, ask:

> Can this capability create, modify, organize, calculate, or consume the existing Project → FurnitureElement → Part model?

If yes, extend around the existing model.

Do not introduce a parallel furniture representation unless there is a strong technical reason.

