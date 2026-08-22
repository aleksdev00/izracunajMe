# Furniture Cutting Assistant — V1 Scope

**Document:** `02\_V1\_SCOPE.md`  
**Version:** 1.0  
**Status:** V1 Scope Definition  
**Platform:** .NET MAUI — Android-first  
**Primary User:** One furniture craftsman  
**Storage:** Local / offline-first


## 1. Purpose of This Document

This document defines the exact scope of Version 1.

Its purpose is to prevent scope creep and to ensure that implementation effort is focused only on the features required to make the application useful for the primary user.

Any feature not explicitly listed as required must be treated as out of scope unless this document is intentionally updated.


## 2. V1 Product Goal

V1 must allow the user to create a furniture project, define the materials used in that project, create arbitrary furniture elements and parts, assign dimensions and materials, define edge banding manually, edit everything freely, and obtain one consolidated final parts list.

The application must work offline and must not require a user account.


## 3. V1 Core Workflow

The required workflow is:

```
`Open application`

`    ↓`

`View projects`

`    ↓`

`Create or open project`

`    ↓`

`Define project materials`

`    ↓`

`Create furniture element`

`    ↓`

`Enter element dimensions`

`    ↓`

`Create or manage parts`

`    ↓`

`Assign materials`

`    ↓`

`Configure edge banding`

`    ↓`

`Review element`

`    ↓`

`Repeat for additional elements`

`    ↓`

`Open final project parts list`

`    ↓`

`Review and correct`
```

This complete workflow must function before V1 can be considered complete.


## 4. Projects

V1 MUST support:

- creating a project;

- viewing all saved projects;

- opening a project;

- renaming a project;

- deleting a project;

- storing an optional project note;

- displaying the last modified date;

- automatically saving project changes locally.

A project must contain:

- project ID;

- project name;

- optional note;

- created timestamp;

- last modified timestamp;

- materials;

- furniture elements.


## 5. Furniture Elements

A project MUST support an unlimited practical number of furniture elements.

A Furniture Element MUST be generic.

V1 MUST NOT require predefined furniture categories.

Each Furniture Element must support:

- element ID;

- user-defined name;

- width;

- height;

- depth;

- optional note;

- associated parts.

Measurements are stored and displayed primarily in millimeters.

Examples of valid element names:

```
`V1`

`D2`

`Viseći levi`

`Element kod prozora`

`Ostrvo`

`Polica iznad vrata`
```

The application must not interpret these names as fixed furniture types.


## 6. Parts

Each Furniture Element MUST support manually created parts.

Each Part must support:

- part ID;

- user-defined name;

- quantity;

- length;

- width;

- selected material;

- edge banding for each edge;

- optional note;

- source/origin metadata if the part is generated in the future.

The user MUST be able to:

- add a new part;

- edit an existing part;

- rename a part;

- change quantity;

- change length;

- change width;

- change material;

- change edge banding;

- duplicate a part;

- delete a part.


## 7. Part Naming

V1 should provide convenient common names where useful, such as:

- Stranica

- Dno

- Gornji deo

- Polica

- Ojačanje

- Front

- Krilo

- Poleđina

However, these are only shortcuts.

The user MUST always be able to enter a completely custom name.

The application must not validate a part based on its name.


## 8. Materials

V1 MUST support a local material catalog.

A Material must contain:

- material ID;

- name;

- code or decor identifier;

- material type;

- thickness.

Required material types:

- Iverica

- Radna ploča

- HDF / Lesonit

- MDF

- Ostalo

Material thickness must be represented as a numeric value in millimeters.

18 mm may be used as a convenient default for newly created chipboard materials, but it must remain editable.


## 9. Project Materials

Each project MUST be able to use multiple materials.

The user must be able to:

- select materials from the local catalog;

- add a material to a project;

- remove unused materials from a project;

- create a custom material;

- assign different materials to different parts.

A project may use different materials for:

- body;

- fronts;

- back panels;

- worktops;

- custom components.


## 10. Initial Material Catalog

V1 may include an initial local material dataset based on commonly used Artinvest products.

This dataset is a convenience only.

V1 MUST NOT require:

- live Artinvest access;

- web scraping;

- supplier API integration;

- internet connection;

- automatic catalog synchronization.

The local catalog must remain usable even if the supplier website is unavailable.


## 11. Custom Materials

The user MUST be able to create custom materials manually.

Required fields:

- name;

- code / decor;

- type;

- thickness.

This feature is required because the material catalog can never be assumed to be complete.


## 12. Edge Bands

V1 MUST support reusable edge-band entries.

An Edge Band should support:

- edge band ID;

- name;

- code / decor;

- type;

- thickness.

The user must be able to create a custom edge band manually.


## 13. Visual Edge Banding

Visual edge banding is a required V1 feature.

Every rectangular Part has four independently configurable edges:

- Top;

- Bottom;

- Left;

- Right.

The application MUST provide a visual board representation.

Conceptual layout:

```
`             GORE`


`      ┌──────────────┐`

`      │              │`

`LEVO  │   720×560    │  DESNO`

`      │              │`

`      └──────────────┘`


`             DOLE`
```

The user taps an edge and selects:

- no edge band;

- a specific edge band.

Different edges may use different edge bands.

V1 MUST NOT automatically recommend or assign edge banding.


## 14. Fronts / Doors

V1 must support fronts and doors as normal Parts.

The application should support entering and storing:

- quantity;

- length;

- width;

- material;

- edge banding;

- luft when required.

The user-facing terminology must use:

**Luft**

Any future front calculation must remain editable.


## 15. Back Panels

Back panels are represented as normal Parts.

The user must be able to assign HDF, hardboard, or another material.

Back panels are optional.

No element must be forced to contain one.


## 16. Element Dimensions

Furniture Elements contain:

- width;

- height;

- depth.

These values provide context for the element and may be used by future calculation features.

In the initial V1 implementation, element dimensions must remain independent from manually entered Part dimensions.

Changing an element dimension must not silently overwrite manually entered part dimensions.


## 17. Calculation Support

V1 architecture MUST support future calculations.

However, V1 implementation must only include calculation rules that are explicitly documented and validated.

The application must not invent woodworking formulas.

At minimum, the data model must allow a Part to distinguish between:

- manually entered values;

- potentially generated/calculated values.

If V1 includes a validated calculation such as internal width:

```
`internalWidth = elementWidth - leftThickness - rightThickness`
```

the result must always remain editable.


## 18. Manual Override Protection

Manual user changes must never be silently lost.

If a future calculation or regeneration operation would replace manually edited values, the application must either:

- preserve the manual values; or

- explicitly warn the user before replacement.

Silent destructive recalculation is not allowed.


## 19. Element Overview

Each element MUST provide a clear overview containing:

- element name;

- width × height × depth;

- number of parts;

- list of parts;

- quick access to add/edit/delete parts;

- quick access to element editing.

This screen should remain optimized for phone use.


## 20. Final Project Parts List

V1 MUST provide a consolidated project parts list.

The final list must show at least:

- source element;

- part name;

- quantity;

- dimensions;

- material;

- material thickness;

- code/decor where available;

- edge banding information.

The user must be able to review the list before using it externally.

The list should support at least one useful organization mode:

- grouped by element.

If implementation remains simple, grouping/filtering by material may also be included.


## 21. Final List Editing

The final list itself is primarily a review view.

Edits should modify the actual underlying Part instead of creating a separate disconnected copy.

The user should be able to tap a listed Part and open its editor.

The final list must always reflect the current project state.


## 22. Local Persistence

V1 MUST use local storage.

SQLite is the preferred persistence mechanism.

The application must persist:

- projects;

- project materials;

- furniture elements;

- parts;

- materials;

- edge bands;

- edge assignments;

- basic application settings.

Closing or restarting the application must not lose saved work.


## 23. Autosave

Normal user changes should be persisted automatically where practical.

The user should not need to repeatedly press a global Save button.

Explicit confirmation should mainly be used for destructive operations.


## 24. Required Delete Confirmation

Confirmation is required before deleting:

- a project;

- an element that contains parts.

A simpler confirmation or undo mechanism may be used for deleting individual parts.

The UX specification will define the exact behavior.


## 25. Validation

V1 must prevent or clearly warn about invalid inputs including:

- empty required names;

- negative dimensions;

- zero dimensions where a physical dimension is required;

- negative quantities;

- quantity equal to zero;

- invalid material thickness;

- assigning a deleted/nonexistent material.

Validation messages must be understandable and shown in Serbian.


## 26. Application Language

V1 UI language:

**Serbian — Latin script**

Required terminology includes:

- Projekti

- Novi projekat

- Materijali

- Elementi

- Delovi

- Lista delova

- Širina

- Visina

- Dubina

- Dužina

- Debljina

- Iverica

- Radna ploča

- Lesonit

- HDF

- Front

- Krilo

- Luft

- Kant

- Kantovanje

- Bez kanta

- Dodaj

- Izmeni

- Obriši

- Dupliraj


## 27. Navigation

V1 navigation must remain simple and shallow.

Suggested primary structure:

```
`Projects`

`Materials`

`Settings`
```

Project-specific workflows use normal hierarchical navigation.

The exact UI navigation is defined in the UI/UX specification.


## 28. Settings

V1 settings should remain minimal.

Required or acceptable settings include:

- default measurement unit display;

- optional default chipboard thickness;

- application information.

Since V1 primarily uses millimeters, unit switching is not required unless implementation is trivial.

Do not build a complex settings area.


## 29. V1 Distribution

V1 does not require Google Play Store publication.

The application may be delivered as a signed Android build installed directly on the primary user's device.

Store deployment must not block V1 completion.


## 30. Required V1 Features

The following features are REQUIRED:

1. Android .NET MAUI application.

2. Projects.

3. Local persistence.

4. Generic furniture elements.

5. Element dimensions.

6. Generic parts.

7. Part quantity and dimensions.

8. Local material catalog.

9. Custom materials.

10. Multiple project materials.

11. Different material thicknesses.

12. Edge-band catalog.

13. Custom edge bands.

14. Visual per-edge banding.

15. Fully editable parts.

16. Part duplication.

17. Part deletion.

18. Front/door support.

19. Luft field support where applicable.

20. Back-panel support.

21. Consolidated final project parts list.

22. Serbian Latin UI.

23. Basic validation.

24. Autosave/local persistence.

25. Release-ready signed Android build.


## 31. Optional V1 Features

These features may be implemented only if all required V1 functionality is complete and stable:

- search inside project parts;

- grouping final parts by material;

- basic sorting;

- share final list as plain text;

- simple PDF export;

- basic reusable templates;

- save element as template;

- material thumbnails;

- quick-copy project;

- project archive.

Optional features must not delay or destabilize required functionality.


## 32. Explicitly Out of Scope

The following features are NOT part of V1:

- AI furniture recognition;

- image recognition;

- camera-based furniture identification;

- automatic measurement from images;

- AR measurement;

- 3D rendering;

- CAD functionality;

- full furniture design;

- sheet nesting;

- cutting optimization;

- waste optimization;

- automatic board quantity calculation;

- automatic supplier ordering;

- Artinvest API integration;

- Artinvest login;

- live web scraping;

- live supplier synchronization;

- price calculation;

- invoicing;

- inventory;

- payments;

- subscriptions;

- user accounts;

- authentication;

- cloud database;

- cloud synchronization;

- teams;

- collaboration;

- admin dashboard;

- analytics;

- push notifications;

- public app-store publication;

- iOS-specific release work.


## 33. Scope Protection Rule

If a proposed V1 feature requires introducing:

- a backend;

- cloud infrastructure;

- supplier dependency;

- authentication;

- significant new platform complexity;

- unverified woodworking logic;

- unrelated business functionality;

it should be rejected from V1 unless the scope document is intentionally revised.


## 34. Definition of Done

V1 is considered complete when the following real-world scenario works reliably:

1. The user installs and opens the application.

2. The user creates a new project.

3. The user adds or selects the required materials.

4. The user creates an arbitrary furniture element.

5. The user enters element dimensions.

6. The user adds all required parts.

7. The user enters or edits part dimensions and quantities.

8. The user assigns the correct material to each part.

9. The user visually selects the required edge banding for each part.

10. The user adds additional elements.

11. The user opens the final consolidated project parts list.

12. The user verifies the complete order information.

13. The user closes the application.

14. The user reopens it later.

15. All project data remains intact and editable.

If this workflow is reliable, V1 has achieved its core purpose.


## 35. V1 Priority Order

When development tradeoffs are necessary, use this priority order:

1. Data correctness

2. Preventing data loss

3. Manual editability

4. Core workflow completeness

5. Usability

6. Calculation convenience

7. Visual polish

8. Optional features

A polished optional feature must never take priority over reliable project and part data.

