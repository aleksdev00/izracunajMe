**Furniture Cutting Assistant — Product Vision**

**Document:** 01\_PRODUCT\_VISION.md  
**Version:** 1.0  
**Status:** V1 Source of Truth  
**Platform:** .NET MAUI — Android-first  
**Primary Language:** Serbian (Latin)  
**Primary User:** Furniture craftsman  
**Operation:** Offline-first


**1. Product Summary**

Furniture Cutting Assistant is a mobile application designed to help a furniture craftsman prepare, organize, verify, and maintain the list of individual parts required to manufacture custom furniture.

The application is initially being developed for one specific furniture craftsman and his real-world workflow.

V1 is intentionally focused on solving this workflow well rather than becoming a complete furniture design or manufacturing platform.

The core workflow is:

**Project → Materials → Elements → Parts → Edge Banding → Review → Final Parts List**

The application assists the craftsman with repetitive preparation and calculation work while keeping the craftsman in complete control of the final result.


**2. Problem**

Custom furniture manufacturing requires breaking larger furniture structures into individual physical parts.

For every part, the craftsman may need to know:

- quantity;

- length;

- width;

- material;

- material decor;

- material thickness;

- required edge banding.

A single job may contain many furniture elements and many individual parts.

Managing this manually introduces repetitive work and creates opportunities for:

- calculation mistakes;

- transcription mistakes;

- forgotten parts;

- incorrect quantities;

- incorrect materials;

- incorrect edge banding;

- inconsistent project organization.

Furniture Cutting Assistant exists to reduce this repetitive work and provide a clear digital representation of the required parts.


**3. Product Goal**

The primary V1 goal is:

Allow a furniture craftsman to create a project, describe its furniture elements and individual parts, assign materials and edge banding, review or modify everything manually, and produce one clear final parts list.

The resulting list can then be used when communicating with a material supplier and cutting service.

For the initial real-world workflow, this supplier may be Artinvest.

However, Artinvest is NOT a technical dependency of the application.


**4. What the Product Is**

Furniture Cutting Assistant is:

- a mobile workshop utility;

- a project organizer;

- a furniture parts organizer;

- a material organizer;

- an edge-banding preparation tool;

- a calculation assistant;

- a final parts-list generator.

The application should make repetitive preparation faster without taking decision-making authority away from the craftsman.


**5. What the Product Is Not**

V1 is NOT:

- CAD software;

- a 3D furniture designer;

- a sheet nesting application;

- a cutting optimization system;

- an ERP system;

- an inventory management system;

- an e-commerce application;

- an Artinvest client application;

- a supplier ordering system;

- a cloud platform;

- a multi-user collaboration system;

- an AI furniture recognition system.

These boundaries are intentional.


**6. Generic Furniture Model**

The application MUST NOT be architecturally restricted to predefined furniture categories.

The core model is:

Project

    └── Furniture Element

            └── Part

A project may represent any job.

Examples include:

- kitchen;

- wardrobe;

- hallway furniture;

- bedroom furniture;

- office furniture;

- retail furniture;

- individual cabinet;

- completely custom construction.

These names have no architectural significance.

Similarly, a Furniture Element may represent anything the craftsman wants.

The system must not require an element to belong to categories such as:

- kitchen cabinet;

- wardrobe;

- shoe cabinet;

- TV cabinet;

- desk.

The user may simply create:

V1

D2

Left cabinet

Upper element

Island

Shelf unit

Custom element

The application must continue to work regardless of the name or intended furniture type.


**7. Parts Are the Core Manufacturing Unit**

A Furniture Element consists of Parts.

A Part represents an individual physical piece that may need to be cut.

Examples may include:

- side panel;

- bottom;

- top;

- shelf;

- reinforcement;

- front;

- door;

- back panel;

- completely custom part.

These names are examples only.

The system MUST allow the user to create a part with any name.

Every Part may contain:

- name;

- quantity;

- length;

- width;

- material;

- edge-banding configuration;

- optional future calculation metadata.

The Part is the primary object used to produce the final project parts list.


**8. Craftsman Control Principle**

The most important product principle is:

The application assists the craftsman. The craftsman remains the authority.

Any value generated or calculated by the application must remain editable.

The user must be able to:

- rename a part;

- change its dimensions;

- change quantity;

- change material;

- change edge banding;

- delete it;

- duplicate it;

- create a completely new part manually.

The application must never lock a calculated dimension because it believes the calculation is correct.

This principle applies to all future automation as well.


**9. Materials**

Furniture projects may contain multiple materials.

The application must not assume that furniture is manufactured only from white chipboard.

Supported material concepts may include:

- chipboard;

- worktops;

- HDF / hardboard;

- MDF;

- other sheet materials.

A Material must support at least:

- name;

- code or decor identifier;

- type;

- thickness.

Material thickness must NEVER be globally hardcoded.

For example, 18 mm chipboard may be a common default, but the architecture must support other thicknesses without code changes.


**10. Supplier Independence**

The initial material catalog may be based on materials available from Artinvest because this matches the primary user's current workflow.

However:

The application must remain supplier-independent.

The application must NOT require:

- Artinvest availability;

- Artinvest authentication;

- Artinvest API access;

- Artinvest website access;

- internet connectivity.

Materials are stored locally.

Users must be able to create custom materials manually.

If a supplier changes its catalog or website, the core application must continue functioning normally.


**11. Edge Banding**

Edge banding is an important property of an individual Part.

A rectangular Part has four independently configurable edges:

- Top;

- Bottom;

- Left;

- Right.

V1 MUST NOT automatically decide which edges require edge banding.

The user selects edge banding manually.

Each edge may independently contain:

- no edge band;

- a selected edge-band material.

Different edges of the same Part may use different edge-band materials.

The primary UI interaction should be visual: the user taps an edge of a rectangular part representation and configures it.


**12. Fronts and Doors**

Furniture fronts and doors are represented as Parts.

The system must support concepts required for front calculation, including:

- quantity;

- dimensions;

- material;

- luft.

The Serbian UI term MUST be:

**Luft**

Do not expose unnecessarily formal terminology to the primary user.

Any automatically calculated front dimensions must remain editable.


**13. Back Panels**

Back panels are also Parts.

They may use a different material from the main furniture body.

For example:

- chipboard body;

- HDF / hardboard back panel.

A furniture element must not be required to contain a back panel.


**14. Calculation Philosophy**

The long-term product may automate common calculations.

Example:

Element width = 600 mm

Board thickness = 18 mm


Internal width:

600 - 18 - 18 = 564 mm

This internal measurement may then be useful for:

- shelves;

- bottoms;

- reinforcement pieces;

- other internal parts.

However, V1 must NOT invent universal woodworking rules.

Only rules that have been explicitly defined and validated should become automated calculations.

Unknown furniture construction logic must remain configurable or manual.

Codex and other development agents MUST NOT invent woodworking formulas based on assumptions.


**15. Templates**

The architecture should support reusable templates in the future.

A template may define a reusable starting structure for an element.

For example:

2 × Side

1 × Bottom

1 × Top

2 × Shelf

1 × Reinforcement

1 × Back

Templates are convenience features.

They MUST NOT become furniture categories or architectural restrictions.

A future user-created template feature may allow:

**Save as Template**

This is intentionally not required for the initial V1 release.


**16. Final Parts List**

A Project must provide one final consolidated parts list.

The list should allow the craftsman to clearly identify:

- source element;

- part name;

- quantity;

- dimensions;

- material;

- material thickness;

- decor/code;

- edge banding.

The final list is primarily a verification and communication tool.

It is NOT a sheet cutting optimization plan.

The external cutting supplier remains responsible for determining how the requested parts are arranged on physical sheets.


**17. Offline-First Principle**

V1 must work without an internet connection.

The core application must require:

- no account;

- no registration;

- no authentication;

- no server;

- no cloud database;

- no subscription.

Projects, materials, elements, parts, and application settings are stored locally on the device.

V1 must remain usable in a workshop without reliable internet access.


**18. Technical Direction**

V1 will be implemented using:

- .NET MAUI;

- C\#;

- MVVM;

- SQLite;

- dependency injection;

- local persistence.

Android is the primary target for V1.

The architecture should avoid unnecessary Android-specific coupling where practical so that future iOS support remains possible.


**19. V1 Distribution**

The initial application is intended for the primary user's personal use.

A signed Android build may be installed directly on the target device.

Public app-store distribution is not a V1 requirement.

The codebase should nevertheless follow normal production-quality practices and should not assume that only one installation will ever exist.


**20. Future Product Direction**

The architecture should allow future additions without requiring a rewrite of the core domain.

Potential future capabilities include:

- reusable templates;

- user-created templates;

- additional calculation rules;

- advanced material catalogs;

- PDF/export functionality;

- sharing;

- cloud backup;

- multi-device synchronization;

- multiple users;

- AI furniture recognition;

- image input;

- AR measurement;

- automatic measurement;

- supplier integrations;

- commercial distribution.

These are NOT V1 requirements.

Future features should build on the same core domain:

Project

    ↓

FurnitureElement

    ↓

Part

    ↓

Material + Edge Banding

For example, a future AI system should create or populate the same FurnitureElement and Part objects that the user creates manually in V1.

The calculation and storage layers should not care whether information originated from:

- manual input;

- a template;

- a calculation engine;

- camera measurement;

- AI.


**21. V1 Success Criterion**

V1 is successful when the primary user can:

1. create a furniture project;

2. define the materials used by that project;

3. create arbitrary furniture elements;

4. enter element dimensions;

5. create and manage arbitrary parts;

6. assign materials to parts;

7. enter or modify part dimensions;

8. configure edge banding visually for individual edges;

9. review all parts;

10. obtain one consolidated final parts list;

11. correct any value before using that list;

12. close and reopen the application without losing the project.

The workflow must be faster and clearer than maintaining the same information manually.


**22. Non-Negotiable Architecture Rules**

The following rules are mandatory:

1. Do not restrict the domain to predefined furniture types.

2. Do not hardcode 18 mm as the only chipboard thickness.

3. Do not hardcode white chipboard as the primary or only decor.

4. Do not make Artinvest a runtime dependency.

5. Do not require internet connectivity.

6. Do not automatically determine edge banding in V1.

7. Do not prevent manual modification of generated values.

8. Do not treat templates as furniture categories.

9. Do not implement unverified woodworking formulas.

10. Do not couple the domain model to the UI.

11. Do not couple calculation logic to persistence.

12. Do not make V1 depend on future AI functionality.

13. Do not implement sheet nesting or cutting optimization as part of the core V1 scope.

14. Do not introduce accounts, cloud infrastructure, or backend services without a future explicit requirement.

15. Preserve the ability to extend the application without rewriting the Project → Element → Part core model.


**23. Product Principle**

When making a V1 product or technical decision, use the following priority:

**Correctness → User control → Simplicity → Speed → Extensibility → Automation**

Automation must never come at the expense of correctness or the craftsman's ability to manually control the result.


