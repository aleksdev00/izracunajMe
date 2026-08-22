# Furniture Cutting Assistant — App Architecture

**Document:** `08\_APP\_ARCHITECTURE.md`  
**Version:** 1.0  
**Status:** V1 Technical Architecture  
**Framework:** .NET MAUI  
**Primary Target:** Android  
**Language:** C\#  
**UI Pattern:** MVVM  
**Persistence:** SQLite  
**Operation:** Offline-first


## 1. Purpose

This document defines the V1 application architecture for Furniture Cutting Assistant.

The architecture must prioritize:

- simplicity;

- maintainability;

- clear separation of concerns;

- reliable local persistence;

- testability;

- future extensibility;

- implementation feasibility within the V1 deadline.

The application must not be over-engineered.

At the same time, shortcuts that create architectural dead-ends are prohibited.


## 2. Architectural Goals

V1 architecture must allow the application to:

- create and manage Projects;

- create generic Furniture Elements;

- create and manage Parts;

- manage Materials;

- manage EdgeBands;

- persist all data locally;

- perform validated calculations;

- configure edge banding visually;

- generate final project parts views;

- remain extensible for future templates, AI, AR, export, and cloud features.


## 3. Primary Architecture

Use:

```
`.NET MAUI`

`    +`

`MVVM`

`    +`

`Application Services`

`    +`

`Repositories`

`    +`

`SQLite`
```

Conceptually:

```
`Views`

`    ↓`

`ViewModels`

`    ↓`

`Application Services`

`    ↓`

`Domain / Calculation Services`

`    ↓`

`Repositories`

`    ↓`

`SQLite`
```

Dependencies must primarily flow downward.


## 4. Layer Responsibilities

### Views

Responsible for:

- rendering UI;

- bindings;

- user interactions;

- navigation triggers;

- visual states.

Views must not contain business rules.


### ViewModels

Responsible for:

- screen state;

- commands;

- validation presentation;

- calling application services;

- translating domain/application results into UI state.

ViewModels must not:

- run SQL;

- calculate furniture dimensions directly;

- access SQLite directly;

- contain supplier logic.


### Application Services

Responsible for coordinating use cases.

Examples:

```
`ProjectService`

`ElementService`

`PartService`

`MaterialService`

`EdgeBandService`

`FinalPartsListService`
```

Application Services orchestrate repositories and domain/calculation services.


### Domain / Calculation Services

Responsible for:

- deterministic calculations;

- reusable domain rules;

- validation logic that belongs outside UI;

- future generic dimension rules.

They must remain independent from MAUI pages.


### Repositories

Responsible for persistence access.

Repositories:

- read data from SQLite;

- persist data;

- execute queries;

- manage persistence transactions.

Repositories must not contain UI logic.


## 5. Dependency Injection

Use the built-in .NET dependency injection system through:

```
`MauiProgram.cs`
```

Register:

- Views;

- ViewModels;

- Services;

- Repositories;

- database abstraction;

- navigation services where needed.

Example conceptual registration:

```
`builder.Services.AddSingleton\<IDatabaseService, DatabaseService\>();`


`builder.Services.AddSingleton\<IProjectRepository, ProjectRepository\>();`

`builder.Services.AddSingleton\<IMaterialRepository, MaterialRepository\>();`

`builder.Services.AddSingleton\<IEdgeBandRepository, EdgeBandRepository\>();`


`builder.Services.AddSingleton\<IProjectService, ProjectService\>();`

`builder.Services.AddSingleton\<IMaterialService, MaterialService\>();`


`builder.Services.AddTransient\<ProjectsPage\>();`

`builder.Services.AddTransient\<ProjectsViewModel\>();`
```

Exact lifetimes should reflect responsibility.

Avoid making everything a singleton by default.


## 6. Recommended Folder Structure

Use a feature-oriented but simple structure.

Recommended:

```
`FurnitureCuttingAssistant/`

`│`

`├── App.xaml`

`├── App.xaml.cs`

`├── AppShell.xaml`

`├── AppShell.xaml.cs`

`├── MauiProgram.cs`

`│`

`├── Domain/`

`│   ├── Entities/`

`│   │   ├── Project.cs`

`│   │   ├── FurnitureElement.cs`

`│   │   ├── Part.cs`

`│   │   ├── Material.cs`

`│   │   ├── EdgeBand.cs`

`│   │   └── EdgeBandAssignment.cs`

`│   │`

`│   ├── Enums/`

`│   │   ├── MaterialType.cs`

`│   │   ├── EdgeBandType.cs`

`│   │   ├── EdgeSide.cs`

`│   │   └── PartValueOrigin.cs`

`│   │`

`│   └── Validation/`

`│`

`├── Application/`

`│   ├── Interfaces/`

`│   ├── Services/`

`│   ├── Models/`

`│   └── Results/`

`│`

`├── Calculations/`

`│   ├── Interfaces/`

`│   ├── Rules/`

`│   └── Services/`

`│`

`├── Data/`

`│   ├── Database/`

`│   ├── Entities/`

`│   ├── Repositories/`

`│   ├── Migrations/`

`│   └── Seed/`

`│`

`├── Features/`

`│   ├── Projects/`

`│   ├── Elements/`

`│   ├── Parts/`

`│   ├── Materials/`

`│   ├── EdgeBanding/`

`│   ├── FinalPartsList/`

`│   └── Settings/`

`│`

`├── Navigation/`

`│`

`├── Resources/`

`│`

`└── Tests/`
```


## 7. Feature Folder Structure

Each feature may contain:

```
`Features/`

`    Projects/`

`        ProjectsPage.xaml`

`        ProjectsPage.xaml.cs`

`        ProjectsViewModel.cs`


`        ProjectDetailsPage.xaml`

`        ProjectDetailsPage.xaml.cs`

`        ProjectDetailsViewModel.cs`
```

This keeps related UI code together.

Avoid one giant:

```
`Views/`

`ViewModels/`
```

directory containing dozens of unrelated files if feature grouping remains manageable.


## 8. Code-Behind Policy

XAML code-behind may contain:

- purely visual interaction logic;

- focus handling;

- animation triggers;

- control-specific UI behavior.

Business logic must not live in code-behind.

Acceptable example:

```
`Animate selected edge.`
```

Not acceptable:

```
`Calculate shelf dimensions.`

`Save Project directly to SQLite.`

`Determine material thickness.`
```


## 9. MVVM Toolkit

Use:

**CommunityToolkit.Mvvm**

where appropriate.

Recommended capabilities:

- `ObservableObject`;

- `ObservableProperty`;

- `RelayCommand`;

- `AsyncRelayCommand`.

This reduces boilerplate and is suitable for Codex-generated implementation.

Avoid custom MVVM infrastructure unless a concrete requirement exists.


## 10. Async Operations

Persistence and potentially expensive operations should use asynchronous APIs where supported.

Example:

```
`Task\<Project\> GetProjectAsync(Guid id);`

`Task SaveProjectAsync(Project project);`
```

UI commands should avoid blocking the main thread.


## 11. Navigation

Use .NET MAUI Shell navigation unless the final design proves it unsuitable.

Recommended top-level routes:

```
`projects`

`materials`

`settings`
```

Project-specific screens use pushed navigation routes.

Examples:

```
`project/\{id\}`

`element/\{id\}`

`part/\{id\}`

`edge-banding/\{partId\}`
```

Do not encode business state only in query-string parameters.

Load entities through services using stable IDs.


## 12. Suggested Screen Structure

V1 screens likely include:

```
`ProjectsPage`

`NewProjectPage`

`ProjectDetailsPage`


`MaterialsPage`

`ProjectMaterialsPage`

`MaterialPickerPage`

`MaterialEditorPage`


`ElementEditorPage`

`ElementDetailsPage`


`PartEditorPage`

`EdgeBandingPage`

`EdgeBandPickerPage`


`FinalPartsListPage`


`SettingsPage`
```

Exact names may change during UX finalization.


## 13. Navigation State

Avoid passing full mutable domain entities directly between screens.

Prefer:

```
`Navigate with entity ID`

`    ↓`

`ViewModel loads current data through service`
```

This reduces stale-object problems.

Example:

```
`part/5c72...`
```

rather than passing an old copied Part instance.


## 14. Autosave Strategy

Normal editing should autosave.

However, autosave must not mean:

```
`Save every keystroke directly to SQLite.`
```

Recommended approach:

- update ViewModel state immediately;

- validate inputs;

- persist on field completion, navigation, explicit logical action, or controlled debounce;

- ensure no valid edits are lost.

Exact debounce timing is a UX/implementation concern.


## 15. Form Editing Models

For edit screens, prefer dedicated editable models rather than binding UI directly to persistence entities if that keeps validation simpler.

Example:

```
`PartEditModel`

`\{`

`    Name`

`    QuantityText`

`    LengthText`

`    WidthText`

`    SelectedMaterialId`

`\}`
```

When valid:

```
`Edit Model`

`    ↓`

`Application Service`

`    ↓`

`Domain Entity`

`    ↓`

`Repository`
```

This avoids storing invalid half-entered UI values in the domain.


## 16. Domain vs Persistence Models

Two approaches are acceptable:

### Option A

Separate Domain Entities and Database Entities.

Preferred if persistence mapping remains manageable.

### Option B

Shared POCOs with persistence handled externally.

Acceptable for V1 if SQLite library does not require polluting domain entities.

Avoid adding persistence attributes everywhere if they strongly couple domain classes to SQLite.


## 17. SQLite Library

Use a stable and lightweight .NET-compatible SQLite solution.

The exact package may be selected during implementation based on current compatibility with the targeted .NET MAUI version.

Requirements:

- async support preferred;

- transactions;

- foreign-key support;

- parameterized queries;

- migration control;

- Android compatibility.

Do not introduce an ORM significantly more complex than V1 requires.


## 18. Database Initialization

At application startup:

```
`Open/Create Database`

`    ↓`

`Enable Foreign Keys`

`    ↓`

`Check Schema Version`

`    ↓`

`Apply Pending Migrations`

`    ↓`

`Apply Catalog Seed Updates`

`    ↓`

`Launch Normal UI`
```

Database initialization must complete before screens rely on persisted data.


## 19. Database Service

Recommended abstraction:

```
`IDatabaseService`

`\{`

`    Task InitializeAsync();`

`    Task ExecuteInTransactionAsync(...);`

`\}`
```

Repositories should rely on this abstraction rather than opening arbitrary independent database files.


## 20. Repository Interfaces

Recommended:

```
`IProjectRepository`

`IFurnitureElementRepository`

`IPartRepository`

`IMaterialRepository`

`IEdgeBandRepository`
```

Repository interfaces belong above the concrete SQLite implementation.


## 21. Project Service

`ProjectService` should coordinate project-level operations.

Examples:

```
`Create project`

`Rename project`

`Delete project`

`Load project overview`

`Update project note`

`List projects`
```

It may coordinate multiple repositories.


## 22. Element Service

`FurnitureElementService` handles:

```
`Create element`

`Update element`

`Delete element`

`Duplicate element if implemented`

`Load element with parts`
```

No furniture-specific behavior belongs here.


## 23. Part Service

`PartService` handles:

```
`Create part`

`Edit part`

`Duplicate part`

`Delete part`

`Assign material`

`Manage manual modification metadata`
```

Part duplication must include edge assignments transactionally.


## 24. Material Service

`MaterialService` handles:

```
`Search materials`

`Filter materials`

`Create custom material`

`Edit material`

`Deactivate material`

`Add material to project`

`Remove material from project`
```

It should enforce dependency-safe removal.


## 25. Edge Band Service

`EdgeBandService` handles:

```
`Search edge bands`

`Create custom edge band`

`Deactivate edge band`

`Assign edge band to Part edge`

`Remove assignment`

`Replace assignment`
```

The service must enforce one assignment per Part + Side.


## 26. Final Parts List Service

The final parts list must be derived, not stored.

Recommended service:

```
`IFinalPartsListService`

`\{`

`    Task\<FinalPartsListModel\> BuildAsync(Guid projectId);`

`\}`
```

It gathers current project Parts and presents them in review-friendly form.

No duplicated final-list table is allowed.


# Calculation Architecture

## 27. Calculation Layer

Calculations live under:

```
`Calculations/`
```

and must remain separate from persistence and UI.

Possible interfaces:

```
`IDimensionCalculationRule`

`IInternalDimensionCalculator`
```


## 28. Generic Rules Only

V1 architecture must prefer generic calculation rules.

Good:

```
`External dimension`

`- first boundary thickness`

`- second boundary thickness`
```

Bad:

```
`KitchenWallCabinetCalculator`
```

Furniture-specific calculators must not become the application foundation.


## 29. Calculation Result Type

Recommended concept:

```
`CalculationResult\<T\>`

`\{`

`    IsSuccess`

`    Value`

`    ErrorCode`

`    ErrorMessage`

`\}`
```

Do not use exceptions for expected invalid calculation inputs.

Example:

```
`Resulting dimension \<= 0`
```

should return a controlled validation result.


## 30. Manual Override

Application Services must respect:

```
`PartValueOrigin`

`IsManuallyModified`
```

Calculation services calculate values.

They do not decide whether a user's manual value may be overwritten.

That policy belongs in application/use-case orchestration.


# Validation Architecture

## 31. Validation Layers

Use three validation levels.

### UI Validation

Fast feedback:

```
`"Unesi širinu."`
```

### Application/Domain Validation

Ensures valid business state.

### Database Constraints

Final safety layer.

No single layer replaces the others.


## 32. Validation Result

Prefer structured validation results.

Conceptually:

```
`ValidationResult`

`\{`

`    IsValid`

`    Errors`

`\}`
```

Errors may reference fields.

This keeps Serbian display messages separate from core technical error codes if needed.


# Error Handling

## 33. Expected Errors

Examples:

- invalid input;

- referenced material is inactive;

- requested entity no longer exists;

- database save failed.

These should produce controlled UI messages.


## 34. Unexpected Errors

Unexpected exceptions should:

- be caught at an appropriate boundary;

- be logged locally;

- show a generic Serbian error;

- not expose stack traces.

Example UI:

```
`Došlo je do greške.`

`Pokušaj ponovo.`
```


## 35. Logging

Use lightweight local logging.

Log:

- migration failures;

- unexpected exceptions;

- database failures;

- seed failures.

Do not add cloud telemetry in V1.

Avoid storing unnecessary personal information in logs.


# State Management

## 36. No Global Mutable Project Singleton

Do not store the entire active Project as one global mutable singleton.

This easily creates stale state.

Prefer service/repository loading and ViewModel-specific state.


## 37. Small Shared State

A small application-state service may hold non-authoritative UI context such as:

```
`LastOpenedProjectId`

`CurrentFilter`
```

but persisted database data remains the source of truth.


# UI Component Strategy

## 38. Reusable Components

Create reusable controls only where they clearly reduce duplication.

Likely candidates:

```
`DimensionInput`

`PartCard`

`MaterialCard`

`EmptyStateView`

`SectionHeader`

`EdgeBandBoardView`
```

Do not create a large custom UI framework.


## 39. EdgeBandBoardView

The visual kantovanje component justifies a dedicated reusable custom control.

Responsibilities:

- display rectangular Part;

- display four edge states;

- expose which edge was tapped;

- visually identify selected bands.

It must NOT:

- query the database;

- open repositories;

- determine which edge should be banded.

The control raises user intent.

ViewModel/service handles state.


## 40. EdgeBandBoardView API

Conceptually:

```
`Length`

`Width`


`TopState`

`RightState`

`BottomState`

`LeftState`


`EdgeTappedCommand`
```

Exact implementation may use BindableProperties.

Keep the component deterministic and testable where possible.


# Styling

## 41. Centralized Resources

Colors, spacing, typography, and common styles should be centralized under MAUI resources.

Example:

```
`Resources/`

`    Styles/`

`        Colors.xaml`

`        Styles.xaml`
```

Do not scatter hardcoded styling values across all pages.


## 42. Design Tokens

After the UI design is finalized, define reusable tokens for:

```
`Primary color`

`Background`

`Surface`

`Text primary`

`Text secondary`

`Error`


`Spacing XS/S/M/L/XL`


`Corner radius`


`Typography sizes`
```

The exact values belong in `09\_UX\_UI\_SPECIFICATION.md`.


# Localization

## 43. Serbian V1 UI

Do not hardcode all UI strings directly into XAML if localization can be kept simple.

Prefer resource-based UI strings where practical.

V1 language:

```
`sr-Latn`
```

This keeps future English or other language support possible.

Do not build a complex localization system beyond normal .NET resource support.


# Performance

## 44. Expected Dataset Size

V1 is local and single-user.

Expected data volumes are modest:

```
`hundreds of Projects`

`thousands of Parts`

`hundreds/thousands of catalog entries`
```

Do not optimize for millions of rows.


## 45. List Loading

Use efficient incremental UI patterns where necessary, but do not introduce pagination complexity without evidence it is needed.

Material catalog search should remain responsive.

Indexed local queries are sufficient.


# Concurrency

## 46. Single-User Model

V1 assumes one user on one device.

No distributed concurrency handling is required.

However, avoid overlapping database writes from rapid UI actions where possible.

Application Services should coordinate write operations.


# Testing Architecture

## 47. Testable Services

Repositories should be interface-based so Services can be tested using:

- in-memory fakes;

- temporary SQLite databases.

Calculation services must be testable without launching MAUI.


## 48. Unit-Test Targets

High-value unit tests include:

```
`dimension calculations`

`manual override policies`

`validation`

`final parts list grouping`

`edge equality rules`

`material deactivation behavior`
```


## 49. Integration-Test Targets

High-value integration tests include:

```
`SQLite migrations`

`repository CRUD`

`cascade deletes`

`RESTRICT behavior`

`duplicate part transaction`

`catalog seed idempotence`
```


# Build and Configuration

## 50. Configuration

V1 should require minimal runtime configuration.

Do not introduce `.env` or remote configuration unless necessary.

Compile-time application metadata is sufficient for:

```
`App version`

`Database filename`

`Seed catalog version`
```


## 51. Secrets

V1 should contain no API keys or secrets because there are no required external services.

If a future feature requires secrets, do not hardcode them in the mobile application without a dedicated security design.


# Android Target

## 52. Android-First

V1 is optimized and tested primarily for Android.

Use platform-neutral MAUI APIs when practical.

Avoid placing core logic under:

```
`Platforms/Android`
```

unless the logic is genuinely Android-specific.


## 53. Device Storage

SQLite database should live in the application's normal private data directory.

Do not rely on publicly writable storage for core persistence.


## 54. App Permissions

V1 should require the minimum possible Android permissions.

Because V1 has:

- no camera;

- no cloud;

- no contacts;

- no location;

it should not request unrelated permissions.

This keeps installation simple and trustworthy.


# Future Extension Points

## 55. Templates

Future template services can be added:

```
`TemplateService`

`TemplateRepository`
```

Templates create normal domain objects.


## 56. AI

Future:

```
`IAIFurnitureAnalysisService`
```

must output application/domain models or proposals.

It must not replace the existing project structure.


## 57. AR

Future AR functionality may be isolated in:

```
`Measurement/`

`    IMeasurementService`
```

and feed dimensions into normal edit models.


## 58. Cloud

Future synchronization should sit around repository/application layers.

Do not redesign the domain to introduce cloud-specific entities unless necessary.


# Prohibited Architecture

## 59. Fat ViewModels

Avoid ViewModels with hundreds or thousands of lines containing:

- SQL;

- calculations;

- catalog logic;

- navigation internals;

- validation;

- formatting;

- persistence transactions.

Extract responsibilities into services.


## 60. Fat Pages

Avoid placing application logic in `.xaml.cs`.

Pages are UI surfaces.


## 61. Static Global Database Access

Prohibited:

```
`Database.Current.Save(...)`
```

from arbitrary code.

Use injected dependencies.


## 62. Business Logic in Repository

Repository should answer:

```
`How do I persist/load this?`
```

not:

```
`How should a furniture part be calculated?`
```


## 63. UI Logic in Domain

Domain must not reference:

```
`Color`

`ThicknessRequest`

`VisualStateManager`

`Page`

`Shell`

`DisplayAlert`
```


## 64. Furniture-Type Architecture

Do not introduce:

```
`Kitchen/`

`Wardrobe/`

`ShoeCabinet/`
```

as domain modules for V1.

The product is generic.


# Recommended V1 Dependency Flow

## 65. Read Operation

```
`Page`

`    ↓`

`ViewModel`

`    ↓`

`Service`

`    ↓`

`Repository`

`    ↓`

`SQLite`
```


## 66. Calculation Operation

```
`Page`

`    ↓`

`ViewModel`

`    ↓`

`Application Service`

`    ↓`

`Calculation Service`

`    ↓`

`Result`

`    ↓`

`ViewModel`
```


## 67. Edge Banding Operation

```
`EdgeBandBoardView`

`    ↓`

`Edge tap event`

`    ↓`

`ViewModel`

`    ↓`

`EdgeBandService`

`    ↓`

`Repository`

`    ↓`

`SQLite`
```


## 68. Final List Operation

```
`FinalPartsListPage`

`    ↓`

`ViewModel`

`    ↓`

`FinalPartsListService`

`    ↓`

`Repositories`

`    ↓`

`Current Project data`
```

No final-list persistence table is involved.


# Definition of Architectural Done

## 69. V1 Architecture Is Complete When

The codebase has:

1. clear Domain models;

2. no furniture-type restriction;

3. service-based use cases;

4. repository-based persistence;

5. SQLite migrations;

6. DI configuration;

7. MVVM screens;

8. calculation services outside UI;

9. reusable visual edge-banding component;

10. local error handling;

11. testable calculation and application layers;

12. no runtime dependency on Artinvest;

13. no backend or cloud dependency;

14. no business logic embedded in MAUI pages.


## 70. Architecture Priority

If choosing between a sophisticated abstraction and a simple implementation that still preserves the documented boundaries, choose the simpler implementation.

The goal is:

**clean enough to extend, simple enough to finish.**

