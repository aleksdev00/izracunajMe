# DCFormaCalc Database & Ownership Strategy

## Database Engine

- **RDBMS:** PostgreSQL (configured for PostgreSQL 17 in `docker/docker-compose.yml`).
- **ORM / Provider:** Entity Framework Core 10 with `Npgsql.EntityFrameworkCore.PostgreSQL` (`10.0.4`).
- **DbContext:** `DCFormaCalc.Infrastructure.Persistence.ApplicationDbContext`, extending `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`.

## Initial Schema (`InitialCreate` Migration)

Generated at `src/DCFormaCalc.Infrastructure/Persistence/Migrations/20261212194128_InitialCreate.cs`:

- **ASP.NET Core Identity Tables:**
  - `AspNetUsers` (`Guid` primary key, plus `DisplayName` and `CreatedAtUtc`)
  - `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`
- **Domain Tables (Phase 0):**
  - `Projects`:
    - `Id` (`uuid`, PK)
    - `OwnerUserId` (`uuid`, FK -> `AspNetUsers.Id` with `ON DELETE CASCADE`, indexed)
    - `Name` (`varchar(150)`, required)
    - `Description` (`varchar(1000)`, nullable)
    - `CreatedAtUtc` (`timestamptz`, required)
    - `UpdatedAtUtc` (`timestamptz`, required)

Future domain entities (`Kitchen`, `Cabinet`, `CabinetComponent`, `Material`, `BoardSpecification`, `ConstructionRule`) already have clean boundaries in `DCFormaCalc.Domain` and will be added to EF Core migrations once Phase 1+ data requirements are finalized.

## Account-Level Data Ownership Strategy

Every user's design and manufacturing data is isolated from all other accounts through three defense-in-depth layers:

1. **Domain & Schema Contract (`IOwnedEntity`):**
   - Every user-scoped aggregate root and child entity implements `IOwnedEntity` (`Guid OwnerUserId`), backed by foreign-key constraints and indexes in PostgreSQL.
2. **EF Core Fail-Closed Global Query Filter:**
   - `ApplicationDbContext.OnModelCreating` configures:
     ```csharp
     builder.Entity<Project>()
         .HasQueryFilter(p => CurrentOwnerUserId != null && p.OwnerUserId == CurrentOwnerUserId);
     ```
   - Unauthenticated or missing user contexts yield zero rows by default rather than exposing data.
3. **Application & API Enforcement:**
   - Endpoints require `[Authorize]`.
   - `CurrentUserService` extracts `UserId` solely from the authenticated JWT `ClaimsPrincipal`.
   - `ProjectService` and `ProjectRepository` bind `OwnerUserId` server-side and verify ownership before returning or mutating any entity. Client-side filtering is never relied upon for authorization.

## Connection & Migration Commands

Configure the connection string securely using User Secrets (never commit credentials):

```powershell
dotnet user-secrets --project src/DCFormaCalc.API set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=dcformacalc;Username=dcformacalc_dev;Password=YOUR_LOCAL_PASSWORD"
```

Apply migrations once PostgreSQL is running and `dotnet-ef` is installed:

```powershell
dotnet ef database update --project src/DCFormaCalc.Infrastructure --startup-project src/DCFormaCalc.API
```

Create future migrations:

```powershell
dotnet ef migrations add <MigrationName> --project src/DCFormaCalc.Infrastructure --startup-project src/DCFormaCalc.API --output-dir Persistence/Migrations
```
