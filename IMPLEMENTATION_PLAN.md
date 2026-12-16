# Phase 1 Implementation Plan: Core Furniture Design Workflow

**Version**: 1.0  
**Status**: Active  
**Owner**: Akodo  
**Target**: 5-7 step flow from project creation to parts list export

---

## Overview

Phase 1 implements the complete furniture design workflow:
1. **Supabase Setup** — PostgreSQL + Auth hosting
2. **User Preferences** — 20+ configurable parameters (onboarding wizard)
3. **Kitchen Layout** — 2D room bounds + openings
4. **Parametric Cabinet Generator** — Base/Wall/Tall/Corner cabinets
5. **2D Blueprint Editor** — Drag-drop, snap, collision, dimensions
6. **3D Viewer** — HybridWebView + Three.js (orbit/pan/zoom)
7. **Cut List Generation** — Parts list with board optimization
8. **Export** — CSV, DXF, JSON

---

## Step 1: Supabase Provisioning & Migration

### Tasks
- [ ] Create Supabase project (free tier)
- [ ] Update `appsettings.json` with Supabase connection string
- [ ] Run existing EF Core migrations against Supabase
- [ ] Configure Supabase Auth (email/password, JWT settings)
- [ ] Test API ↔ Supabase connectivity

### Files to Modify
- `src/DCFormaCalc.API/appsettings.json` — connection string
- `src/DCFormaCalc.Infrastructure/DependencyInjection.cs` — ensure Supabase-compatible config

### Acceptance Criteria
- `dotnet ef database update` succeeds against Supabase
- Register/Login API endpoints work
- Existing tests pass with Supabase DB

---

## Step 2: User Preferences Entity & API

### Domain
- [ ] Add `UserPreferences` entity in `DCFormaCalc.Domain.Entities`
  ```csharp
  public sealed class UserPreferences : BaseEntity, IOwnedEntity
  {
      // 20+ JSONB fields for all configurable parameters
  }
  ```
- [ ] Add to `ApplicationDbContext` with global query filter

### Application
- [ ] `IUserPreferencesService` + `UserPreferencesService`
- [ ] `GetPreferencesAsync`, `UpdatePreferencesAsync`, `GetDefaultPreferencesAsync`
- [ ] DTOs: `UserPreferencesDto`, `UpdatePreferencesRequest`

### API
- [ ] `PreferencesController`:
  - `GET /api/v1/preferences` — get current user's preferences
  - `PUT /api/v1/preferences` — update preferences
  - `GET /api/v1/preferences/defaults` — get system defaults

### Database
- [ ] Create migration for `UserPreferences` table

### Acceptance Criteria
- Authenticated user can GET/PUT their preferences
- Defaults returned for new users
- Preferences persisted in PostgreSQL JSONB

---

## Step 3: Onboarding Wizard (Mobile)

### Mobile Screens
- [ ] `OnboardingPage.xaml` + `OnboardingViewModel`
- [ ] Stepper UI: 4-5 steps covering all 20+ parameters
  - Step 1: Units & Standards (mm/cm, EU/US/Industrial)
  - Step 2: Construction (joinery type, hole pattern, clearances)
  - Step 3: Materials (default board, edge banding, grain direction)
  - Step 4: Cabinet Catalog (enabled types, standard sizes)
  - Step 5: Naming & Export (naming convention, output formats)
- [ ] Validation per step, summary before save
- [ ] Call `PUT /api/v1/preferences` on completion
- [ ] Skip if preferences already exist → redirect to Projects

### Parameters List (20+)
| Category | Parameters |
|----------|------------|
| **Units** | Primary unit (mm/cm), decimal precision, angle unit |
| **Standards** | Construction standard (EU/US/Custom), hole system (32mm/25mm/other) |
| **Joinery** | Primary (dowel/cam/confirmat/pocket), secondary, glue type |
| **Clearances** | Door gap, drawer gap, hinge clearance, filler width, toe kick |
| **Materials** | Default board thickness, edge band thickness, grain direction |
| **Cabinet Types** | Enable Base/Wall/Tall/Corner, standard widths, max dimensions |
| **Hardware** | Hinge type, drawer slide type, handle style, shelf pin type |
| **Naming** | Project prefix, cabinet code format, component code format |
| **Export** | CSV columns, DXF layers, JSON schema version |

### Acceptance Criteria
- New user sees wizard on first login
- All 20+ parameters editable with validation
- Preferences saved to API, usable immediately
- Experienced users can re-run wizard from Settings

---

## Step 4: Kitchen Entity & 2D Layout

### Domain
- [ ] Extend `Kitchen` entity:
  ```csharp
  public sealed class Kitchen : BaseEntity, IOwnedEntity
  {
      // Existing: OwnerUserId, ProjectId, Name
      // New:
      public int WidthMm { get; private set; }
      public int DepthMm { get; private set; }
      public int HeightMm { get; private set; }
      public IReadOnlyList<WallOpening> Openings { get; } // doors, windows, appliances
      public IReadOnlyList<WallSegment> Walls { get; } // for non-rectangular rooms
  }
  ```
- [ ] `WallOpening` (type, position, width, height, heightFromFloor)
- [ ] `WallSegment` (start, end, thickness) for polygonal rooms

### Application
- [ ] `IKitchenService` + `KitchenService`
- [ ] CRUD for Kitchen + Openings + Walls
- [ ] Validation: openings within walls, no overlaps

### API
- [ ] `KitchensController`:
  - `POST /api/v1/projects/{projectId}/kitchens`
  - `GET /api/v1/projects/{projectId}/kitchens`
  - `PUT /api/v1/kitchens/{id}`
  - `POST /api/v1/kitchens/{id}/openings`
  - `PUT /api/v1/kitchens/{id}/walls`

### Mobile
- [ ] `KitchenPage.xaml` — 2D room editor
  - Canvas: draw rectangle (simple) or polygon (advanced)
  - Add openings: drag door/window/appliance onto walls
  - Dimension labels, snap to grid
  - Save → navigate to Cabinet Layout

### Acceptance Criteria
- User can define rectangular room (W×D×H)
- User can add doors/windows/appliances to walls
- Data persisted via API
- Room validation prevents impossible layouts

---

## Step 5: Parametric Cabinet Generator

### Domain
- [ ] Extend `Cabinet` entity:
  ```csharp
  public sealed class Cabinet : BaseEntity, IOwnedEntity
  {
      // Existing: OwnerUserId, KitchenId, Name
      // New:
      public CabinetType Type { get; private set; } // Base, Wall, Tall, Corner
      public CabinetConfiguration Config { get; private set; } // JSON params
      public int PositionX { get; private set; } // mm from room origin
      public int PositionY { get; private set; }
      public int RotationDegrees { get; private set; } // 0, 90, 180, 270
  }
  ```
- [ ] `CabinetConfiguration` record: width, height, depth, doorCount, drawerCount, drawerHeights, shelfCount, hingeSide, etc.
- [ ] Extend `CabinetComponent` with geometry:
  ```csharp
  public sealed class CabinetComponent : BaseEntity, IOwnedEntity
  {
      // Existing: OwnerUserId, CabinetId, Name
      // New:
      public ComponentType Type { get; private set; } // Side, Bottom, Top, Shelf, Door, DrawerFront, DrawerBox, Back
      public int WidthMm { get; private set; }
      public int HeightMm { get; private set; }
      public int DepthMm { get; private set; } // thickness for panels
      public int Quantity { get; private set; }
      public int MaterialId { get; private set; }
      public BoardSpecificationId BoardSpecId { get; private set; }
      public MachiningInstructions Machining { get; private set; } // drilling, edgebanding, dados
  }
  ```

### Application
- [ ] `ICabinetGenerator` + `CabinetGenerator` (core service)
  ```csharp
  public interface ICabinetGenerator
  {
      Cabinet Generate(CabinetType type, CabinetConfiguration config, ConstructionRule ruleSet);
      IReadOnlyList<CabinetComponent> GenerateComponents(Cabinet cabinet, ConstructionRule ruleSet);
  }
  ```
- [ ] Implementation per cabinet type:
  - **Base**: sides, bottom, top (optional), back, shelves, doors, drawers, toe kick
  - **Wall**: sides, bottom, top, back, shelves, doors (no drawers typically)
  - **Tall**: sides, bottom, top, back, fixed shelves, doors (upper/lower), optional drawers
  - **Corner**: blind (filler + door), lazy susan (rotating shelves), diagonal (angled front)
- [ ] `ConstructionRule` integration: hole positions, dowel patterns, cam lock locations

### API
- [ ] `CabinetsController`:
  - `POST /api/v1/kitchens/{kitchenId}/cabinets` — create from generator
  - `GET /api/v1/kitchens/{kitchenId}/cabinets`
  - `PUT /api/v1/cabinets/{id}` — update position/config
  - `DELETE /api/v1/cabinets/{id}`
  - `POST /api/v1/cabinets/{id}/generate-components` — trigger component generation

### Mobile
- [ ] `CabinetLibraryPage` — select cabinet type + configure parameters
- [ ] `CabinetLayoutPage` — 2D drag-drop from library onto kitchen plan
  - Snap to grid (32mm), collision detection
  - Visual feedback: green=valid, red=collision
  - Cabinet properties panel (edit config in-place)

### Acceptance Criteria
- Generator produces valid `Cabinet` + `CabinetComponent` tree for all 4 types
- Components have correct dimensions per config + construction rules
- Components include machining instructions (drill patterns, edgebanding)
- Mobile: drag-drop cabinets in 2D, real-time validation

---

## Step 6: 2D Blueprint Editor

### Mobile (Primary)
- [ ] `BlueprintPage.xaml` — full 2D editor
  - **Canvas**: SkiaSharp or MAUI GraphicsView
  - **Layers**: Room walls, openings, cabinets, dimensions, grid
  - **Tools**: Select, Pan, Zoom, Add Cabinet, Add Dimension, Measure
  - **Cabinet rendering**: outline, door swings, drawer fronts, labels
  - **Snap**: 32mm grid, wall edges, cabinet edges
  - **Collision**: prevent overlap, highlight conflicts
  - **Dimension lines**: auto between cabinets/walls, editable

### Features
- [ ] Undo/Redo stack
- [ ] Multi-select (shift+click)
- [ ] Copy/Paste cabinets
- [ ] Align/Distribute selected cabinets
- [ ] Export to DXF (2D)

### Acceptance Criteria
- Smooth 60fps pan/zoom on 5-year-old Android
- Cabinets render correctly with doors/drawers
- Dimensions accurate to 1mm
- DXF export opens in CAD software

---

## Step 7: 3D Viewer (HybridWebView + Three.js)

### Architecture
```
MAUI App (C#) ←→ JS Bridge ←→ HybridWebView ←→ Three.js Scene (JS)
     │                                              │
     └─ Cabinet data (JSON) ────────────────────────┘
```

### Implementation
- [ ] `ThreeScene.js` — Three.js module
  - Scene setup: camera (orbit controls), lights, ground plane
  - Cabinet meshes: BoxGeometry per component, merged by cabinet
  - Materials: wood texture, edge banding color, transparency for glass doors
  - Interactions: orbit/pan/zoom, click cabinet → highlight + info panel
- [ ] `HybridWebView` in MAUI:
  - Load local `three.html` (embedded resource)
  - `SendCabinetDataAsync(cabinetsJson)` → JS `updateScene(data)`
  - `OnCabinetSelected` ← JS `postMessage({type: 'select', id})`
- [ ] `ThreeDPage.xaml` — MAUI page with HybridWebView + toolbar
  - Toolbar: Reset view, Wireframe toggle, Measurements toggle, Screenshot

### Data Flow
1. Mobile loads cabinets from API
2. Serialize to JSON (position, rotation, components with dimensions)
3. Send to WebView via `EvaluateJavaScriptAsync`
4. Three.js builds/updates scene
5. User interacts → selection events back to MAUI → show cabinet details

### Acceptance Criteria
- 3D loads in <3 seconds for 20 cabinets
- Orbit/pan/zoom smooth (60fps)
- Cabinet selection works → shows details in MAUI UI
- No memory leaks on page navigation

---

## Step 8: Cut List Generation & Board Optimization

### Domain
- [ ] `CutListService` in Application
  ```csharp
  public sealed class CutListItem
  {
      public Guid ComponentId { get; }
      public string ComponentName { get; }
      public int WidthMm { get; }
      public int HeightMm { get; }
      public int Quantity { get; }
      public Guid MaterialId { get; }
      public string MaterialName { get; }
      public int BoardSpecId { get; }
      public string GrainDirection { get; } // "width" | "height"
      public EdgebandingRequirements Edgebanding { get; }
  }

  public sealed class NestingResult
  {
      public IReadOnlyList<BoardLayout> Boards { get; }
      public double UtilizationPercent { get; }
      public int OffcutsCount { get; }
  }
  ```
- [ ] **Nesting Algorithm**: Guillotine or MaxRects bin packing (2D)
  - Input: list of parts (W×H×qty), board specs (W×H×qty available)
  - Output: board layouts with part placements, offcuts
  - Respect grain direction, edgebanding requirements

### API
- [ ] `CutListController`:
  - `POST /api/v1/projects/{projectId}/cutlist` — generate
  - `GET /api/v1/projects/{projectId}/cutlist` — retrieve
  - `GET /api/v1/projects/{projectId}/cutlist/export?format=csv|dxf|json`

### Mobile
- [ ] `CutListPage` — review parts list
  - Grouped by material/board spec
  - Show board layouts (visual)
  - Utilization % per board
  - Export buttons

### Acceptance Criteria
- Nesting achieves >85% utilization typical
- Handles grain direction constraints
- Edgebanding calculated per part
- Export CSV matches industry format (part ID, W, H, Qty, Material, Edgebanding)

---

## Step 9: Export & Polish

### Export Formats
| Format | Content | Use Case |
|--------|---------|----------|
| **CSV** | Cut list (part, W, H, Qty, Material, Edgebanding) | CNC software, spreadsheet |
| **DXF** | 2D cabinet layouts + room | CAD, manufacturing |
| **JSON** | Full project (room, cabinets, components, prefs) | Backup, interop, Version 2 |

### Mobile Polish
- [ ] Settings page (preferences, account, about)
- [ ] Offline support (cache last project)
- [ ] Error handling + user-friendly messages
- [ ] Loading states, empty states
- [ ] Accessibility (labels, contrast, font scaling)

### API Polish
- [ ] Rate limiting, request validation
- [ ] OpenAPI/Swagger documentation
- [ ] Health checks (DB, Supabase Auth)

---

## Dependencies & Order

```
Step 1 (Supabase) 
    → Step 2 (Preferences API)
    → Step 3 (Onboarding Mobile)
    → Step 4 (Kitchen API + Mobile)
    → Step 5 (Cabinet Generator API)
    → Step 6 (2D Blueprint Mobile) ← parallel with Step 7
    → Step 7 (3D Viewer Mobile)
    → Step 8 (Cut List API + Mobile)
    → Step 9 (Export + Polish)
```

---

## Effort Estimates

| Step | Backend | Mobile | Total |
|------|---------|--------|-------|
| 1. Supabase | 4h | - | 4h |
| 2. Preferences | 8h | - | 8h |
| 3. Onboarding | - | 16h | 16h |
| 4. Kitchen | 8h | 12h | 20h |
| 5. Cabinet Gen | 16h | 8h | 24h |
| 6. 2D Blueprint | - | 24h | 24h |
| 7. 3D Viewer | - | 16h | 16h |
| 8. Cut List | 12h | 8h | 20h |
| 9. Export/Polish | 4h | 12h | 16h |
| **Total** | **52h** | **96h** | **~148h** |

---

## Risks & Mitigations

| Risk | Probability | Impact | Mitigation |
|------|-------------|--------|------------|
| HybridWebView perf on low-end Android | High | High | Test early, fallback to 2D-only mode |
| Parametric generator complexity | Medium | High | Start with Base cabinet only, add types incrementally |
| Nesting algorithm edge cases | Medium | Medium | Use proven library (RectPackSharp), extensive tests |
| Supabase free tier limits | Low | High | Monitor usage, plan upgrade path |
| 20+ parameter UX overwhelm | High | Medium | Progressive disclosure, presets, validation |

---

## Definition of Done (Phase 1)

- [ ] Supabase project running, migrations applied
- [ ] New user completes onboarding wizard → preferences saved
- [ ] User creates project → defines kitchen → adds cabinets in 2D
- [ ] 2D blueprint shows accurate dimensions, exports DXF
- [ ] 3D viewer loads scene, orbit/pan/zoom works
- [ ] Cut list generated with nesting >85% utilization
- [ ] CSV/DXF/JSON exports valid and complete
- [ ] All API endpoints tested, documented
- [ ] Mobile app builds (Debug/Release), installs on Android 7+
- [ ] Code review completed, tests pass (>80% coverage on new code)