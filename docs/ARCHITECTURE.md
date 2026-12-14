# DCFormaCalc Architecture

## Overview

DCFormaCalc follows a clean, modular layered architecture separating mobile presentation, HTTP API transport, application orchestration, domain rules, and PostgreSQL persistence.

```text
+-------------------------------------------------------------------+
|                     DCFormaCalc.Mobile (.NET MAUI)                |
|   Views (XAML)  --->  ViewModels (MVVM)  --->  ApiClient (HTTP)   |
+-------------------------------------------------------------------+
                                  |
                             HTTPS / REST (JSON + JWT Bearer)
                                  v
+-------------------------------------------------------------------+
|                        DCFormaCalc.API (ASP.NET Core)             |
|   Controllers / Auth / Health Checks / Global Exception Handler   |
+-------------------------------------------------------------------+
         |                                           |
         v                                           v
+-----------------------------+     +-------------------------------+
|  DCFormaCalc.Application    |     |  DCFormaCalc.Infrastructure   |
|  Services, DTOs, Interfaces |<----|  EF Core, Npgsql, Identity,   |
+-----------------------------+     |  JWT Token Service, Repos     |
         |                          +-------------------------------+
         v                                           |
+-----------------------------+                      |
|     DCFormaCalc.Domain      |                      v
|  Entities, IOwnedEntity,    |           +---------------------+
|  DomainException, Rules     |           |     PostgreSQL      |
+-----------------------------+           +---------------------+
```

## Layer Responsibilities

### `DCFormaCalc.Domain` (`net10.0`)
- Zero external NuGet or framework dependencies.
- Defines core domain primitives (`BaseEntity`, `IOwnedEntity`, `DomainException`) and initial structural boundaries for:
  - `User`
  - `Project`
  - `Kitchen`
  - `Cabinet`
  - `CabinetComponent`
  - `Material`
  - `BoardSpecification`
  - `ConstructionRule`
- Enforces invariant validation inside constructors and state-mutation methods.
- Contains no persistence, HTTP, UI, or speculative furniture calculation formulas.

### `DCFormaCalc.Application` (`net10.0`)
- Depends only on `DCFormaCalc.Domain` and `Microsoft.Extensions.DependencyInjection.Abstractions`.
- Defines transport-agnostic contracts (`ICurrentUserService`, `IAuthService`, `IProjectRepository`, `IProjectService`) and request/response DTOs.
- Enforces account-level ownership rules in application services (`ProjectService`) using `ICurrentUserService.UserId` resolved exclusively from validated request claims.

### `DCFormaCalc.Infrastructure` (`net10.0`)
- Implements `ApplicationDbContext` (`IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`) targeting PostgreSQL via `Npgsql.EntityFrameworkCore.PostgreSQL`.
- Implements ASP.NET Core Identity user storage, password hashing/lockout, and JWT Bearer token generation (`JwtTokenService`, `IdentityAuthService`).
- Implements `IProjectRepository` and fail-closed EF Core global query filters on owned entities.

### `DCFormaCalc.API` (`net10.0`)
- Composition root for backend services, JWT Bearer authentication, authorization, OpenAPI/Swagger (in Development), RFC 7807 `ProblemDetails` exception handling, and health checks:
  - `GET /health` — API liveness probe
  - `GET /health/ready` — PostgreSQL readiness probe
  - `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `GET /api/v1/auth/me`
  - `GET /api/v1/projects`, `GET /api/v1/projects/{id}`, `POST /api/v1/projects`

### `DCFormaCalc.Mobile` (`net10.0-android`)
- .NET MAUI mobile client targeting Android first (iOS planned later).
- Strictly communicates with the backend via HTTP (`ApiClient` using `IHttpClientFactory`). Never connects directly to PostgreSQL.
- Uses MVVM (`CommunityToolkit.Mvvm`) with zero business logic in XAML code-behind.
- Stores JWT access tokens on-device using MAUI `SecureStorage` (`SecureAuthTokenStore`).

## Security & Ownership Boundaries

1. **No direct DB access from mobile:** All mobile reads and writes pass through authenticated REST endpoints.
2. **No manual password storage:** ASP.NET Core Identity (`UserManager<ApplicationUser>`) manages password hashing and lockout.
3. **Server-side ownership enforcement:** `OwnerUserId` is never accepted from client payloads; it is derived exclusively from the verified JWT `NameIdentifier`/`sub` claim (`CurrentUserService`) and enforced in both `ProjectService` and `ApplicationDbContext` global query filters.
4. **Secret hygiene:** Connection strings and `Jwt:SigningKey` are excluded from source control (`appsettings.json` contains empty placeholders).
