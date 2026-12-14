# DCFormaCalc Technical Decisions (ADRs)

## ADR-001: .NET 10 LTS and Target Framework Alignment
- **Context:** Environment inspection showed `.NET SDK 10.0.400` installed with `maui-android 10.0.20/10.0.100` and `android 36.1.69/10.0.100`. No .NET 8 or .NET 9 SDKs or `maui-ios` workloads are installed.
- **Decision:** Standardize backend, shared libraries, and test projects on `net10.0` (.NET 10 LTS) and `DCFormaCalc.Mobile` on `net10.0-android`.
- **Rationale:** .NET 10 is the active supported LTS release matching the installed MAUI workload (`10.0.20`). Targeting `net10.0-android` aligns with "Android first, iOS later" and avoids cross-compiling unsupported iOS/macOS targets on Windows. `net10.0-ios` can be added to `<TargetFrameworks>` when macOS/Xcode build agents are introduced.

## ADR-002: Clean Modular Layering Without Speculative Abstractions
- **Context:** DCFormaCalc requires long-term separation between domain calculation logic, persistence, API transport, and MAUI UI.
- **Decision:** Use five focused projects (`Domain`, `Application`, `Infrastructure`, `API`, `Mobile`) without introducing MediatR, generic repositories over every entity, or speculative furniture formulas in Phase 0.
- **Rationale:** Keeps dependencies strictly inward (`API` -> `Application`/`Infrastructure` -> `Domain`) while avoiding unnecessary ceremony before Phase 1+ requirements are finalized.

## ADR-003: Authentication & Mobile-to-API Integration (Identity + JWT Bearer)
- **Context:** The MAUI mobile client must authenticate individual users over HTTP without connecting directly to PostgreSQL or storing passwords manually.
- **Decision:** Use ASP.NET Core Identity (`IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`) for credential hashing, lockout, and user persistence, paired with stateless JWT Bearer authentication (`Microsoft.AspNetCore.Authentication.JwtBearer`) and MAUI `SecureStorage` on the client.
- **Rationale:** Stateless JWT Bearer tokens integrate cleanly with mobile `HttpClient` requests, Swagger/OpenAPI bearer testing, and `ICurrentUserService` claim extraction. Refresh tokens can be layered in Phase 1 without changing the core Identity schema.

## ADR-004: Defense-in-Depth Account Ownership Isolation
- **Context:** Every user's projects and furniture data must remain strictly isolated from other users, without relying on client-side filtering.
- **Decision:** Enforce ownership across three layers:
  1. `IOwnedEntity` (`OwnerUserId`) with PostgreSQL FK and index.
  2. Fail-closed EF Core global query filter on `ApplicationDbContext` (`CurrentOwnerUserId != null && p.OwnerUserId == CurrentOwnerUserId`).
  3. Server-side `ICurrentUserService.UserId` claim extraction and explicit ownership checks in `ProjectService` and `ProjectRepository`.
- **Rationale:** Prevents accidental cross-tenant data leakage even if a future query forgets a `.Where(x => x.OwnerUserId == ...)` clause.

## ADR-005: Secret-Free Source Control & Resilient Startup
- **Context:** Neither PostgreSQL nor User Secrets may be configured immediately after cloning, yet `GET /health` and Swagger must remain inspectable without committing secrets.
- **Decision:** Keep `ConnectionStrings:DefaultConnection` and `Jwt:SigningKey` empty in `appsettings.json`. When unconfigured, `Program.cs` logs explicit warnings, uses an ephemeral in-memory CSPRNG signing key solely to satisfy JWT middleware initialization (preventing forged tokens), and reports `/health/ready` as `Unhealthy` while `/health` reports API liveness.
- **Rationale:** Zero credentials in source control, fail-closed token issuance/validation, and immediate local diagnostics.
