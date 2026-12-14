# DCFormaCalc Roadmap

## Phase 0 — Project Foundation (`Pilot v0.1`) — Current
- [x] Environment inspection and .NET 10 LTS + MAUI compatibility alignment
- [x] Clean solution structure (`Domain`, `Application`, `Infrastructure`, `API`, `Mobile`, `Tests`)
- [x] Domain architectural boundaries (`User`, `Project`, `Kitchen`, `Cabinet`, `CabinetComponent`, `Material`, `BoardSpecification`, `ConstructionRule`)
- [x] ASP.NET Core Web API with Identity, JWT Bearer setup, Swagger/OpenAPI, health checks, and `ProblemDetails`
- [x] EF Core + PostgreSQL integration, initial migration (`InitialCreate`), and account-level ownership isolation
- [x] .NET MAUI Android shell with CAD/manufacturing initial screen and HTTP `ApiClient`
- [x] Unit tests for Domain and Application layers
- [x] Architecture, database, setup, roadmap, and ADR documentation

## Phase 1 — Authentication UX, Projects & Material Catalog
- Mobile sign-in / registration screens integrated with `/api/v1/auth/*` and `SecureStorage`
- Full CRUD for `Project`, `Kitchen`, `Material`, and `BoardSpecification`
- PostgreSQL migrations for kitchen and material catalog tables
- Integration tests against containerized PostgreSQL

## Phase 2 — Parametric Cabinet Configurator & Construction Rules
- Kitchen layout and cabinet catalog definitions (base, wall, tall, corner units)
- Configurable `ConstructionRule` engine (board thickness, back panel offsets, clearances, edge banding)
- Deterministic `CabinetComponent` generation service with comprehensive calculation unit tests

## Phase 3 — 2D/3D Visualization & Cut-List Output
- 2D front/plan elevation rendering and interactive 3D cabinet preview in MAUI
- Manufacturing cut-list generation, grain direction rules, edge-banding summaries, and export (PDF/CSV)
- iOS target enablement (`net10.0-ios`)
