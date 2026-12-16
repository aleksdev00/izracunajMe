# ADR-0001: Phase 1 Architecture Decisions

**Date**: 2026-12-16
**Status**: accepted
**Deciders**: Akodo operator + AI agent

## Context

The DCFormaCalc pilot project has established a Clean Architecture foundation with Domain, Application, Infrastructure, API, and Mobile (MAUI) layers. Phase 1 requires implementing the core furniture design workflow: user configuration → parametric cabinet generation → 2D blueprint → 3D review → cut list export.

Key constraints:
- No hosted DB yet → using Supabase (PostgreSQL + Auth) from start
- Free-form user configuration (20+ parameters) on first login
- Parametric cabinet generator (code-driven, not fixed catalog)
- 2D blueprint + Basic 3D (HybridWebView + Three.js) in MAUI Android
- 5-7 step flow from project creation to parts list
- Construction: Dowels + Cam Locks (System 32) as default, user-configurable
- Units: mm/cm (stored as mm, display per preference)

## Decision

### 1. Data Persistence: Supabase from Start
- Provision Supabase project for PostgreSQL + Auth immediately
- Use existing EF Core + Identity infrastructure, point connection string to Supabase
- Migrate existing migrations to Supabase

### 2. User Configuration: Onboarding Wizard with Free-Form Parameters
- 20+ configurable parameters stored in new `UserPreferences` entity (JSONB in PostgreSQL)
- Parameters: units, joinery, materials, clearances, naming, hardware, standards, tolerances
- Wizard shown on first login, editable in Settings later
- Stored server-side, synced to mobile via API

### 3. Cabinet Generation: Parametric Generator (Code-Driven)
- `CabinetGenerator` service in Application layer
- Generates `Cabinet` + `CabinetComponent` entities from parameters
- Cabinet types: Base, Wall, Tall, Corner (blind, lazy susan, diagonal)
- Each cabinet type has parameter schema (width, height, depth, door count, drawer config, etc.)

### 4. Kitchen Layout: 2D Blueprint + Basic 3D
- **2D**: Canvas-based (SkiaSharp or MAUI GraphicsView) for top-down layout
  - Drag-drop cabinets, snap to grid, collision detection
  - Blueprint styling: dimensions, labels, wall outlines, openings
- **3D**: HybridWebView + Three.js (WebGL in WebView)
  - Simple scene: boxes for cabinets, orbit/pan/zoom camera
  - JS bridge for cabinet data sync from .NET → Three.js
  - Defer drag-drop in 3D to Phase 2

### 5. Workflow: 7-Step Flow
1. **Create Project** — name, description
2. **Configure Standards** — onboarding wizard (or Settings)
3. **Define Kitchen** — 2D room bounds + openings (doors/windows/appliances)
4. **Add Cabinets** — parametric generator, drag-drop in 2D
5. **Review 3D** — orbit camera, verify clearances
6. **Generate Parts** — cut list with BoardSpecification nesting
7. **Export** — CSV (cut list), DXF (2D), JSON (full project)

### 6. Construction Rules: Extensible System
- `ConstructionRule` entity stores rule set (name, description, JSON params)
- Default: System 32 (dowels + cam locks, 32mm hole pattern)
- User can create custom rule sets (confirmat, pocket hole, etc.)
- Generator reads active rule set for joinery calculations

### 7. Units System
- Internal storage: **millimeters (int)** for precision
- Display: mm or cm per user preference (divide by 10 for cm)
- API accepts/returns mm; mobile converts for display

## Alternatives Considered

### Data Persistence
- **SQLite local-first**: Rejected — requires sync engine, conflict resolution complexity
- **In-memory/JSON**: Rejected — no persistence across sessions, not production-viable

### 3D Implementation
- **SkiaSharp 3D**: Rejected — experimental, limited 3D support, no ecosystem
- **OpenTK/Silk.NET**: Rejected — high complexity, manual OpenGL ES management
- **Defer 3D**: Rejected — user explicitly wants basic 3D in Phase 1

### Cabinet Catalog
- **Fixed SKU catalog**: Rejected — doesn't support parametric customization
- **Hybrid presets**: Accepted as future enhancement (Phase 2+)

## Consequences

### Positive
- Supabase gives hosted PostgreSQL + Auth + Realtime + Storage immediately
- Parametric generator enables infinite cabinet variations
- HybridWebView + Three.js leverages mature JS 3D ecosystem
- 7-step flow maps to clear UI screens
- JSONB preferences allow schema evolution without migrations

### Negative
- HybridWebView adds WebView overhead, potential memory/performance issues on low-end Android
- Free-form 20+ parameters = complex onboarding UX, validation burden
- Parametric generator complexity grows with cabinet types
- Supabase free tier limits (500MB DB, 2GB bandwidth) may constrain growth

### Risks
- **WebView ↔ .NET bridge**: Debugging JS/.NET boundary is hard. Mitigation: structured message protocol, comprehensive logging
- **Parameter explosion**: 20+ settings may overwhelm users. Mitigation: progressive disclosure, presets, validation
- **Supabase vendor lock-in**: Mitigation: standard PostgreSQL, portable EF Core migrations