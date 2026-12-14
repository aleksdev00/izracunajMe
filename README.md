# DCFormaCalc

**Furniture Design & Manufacturing — Pilot v0.1**

DCFormaCalc is a modular furniture design and manufacturing calculation platform initially focused on kitchen furniture. It pairs a .NET MAUI mobile client (Android first, iOS later) with an ASP.NET Core Web API and PostgreSQL backend.

> **Current Stage:** Phase 0 — Project Foundation (`Pilot v0.1`).  
> Cabinet configurators, 2D/3D visualization, and manufacturing cut-list calculation engines are scheduled for subsequent phases.

## Solution Structure

```text
DCFormaCalc/
├── src/
│   ├── DCFormaCalc.Mobile/           # .NET MAUI client (net10.0-android)
│   ├── DCFormaCalc.API/              # ASP.NET Core Web API (net10.0)
│   ├── DCFormaCalc.Domain/           # Core entities, ownership contracts, domain exceptions
│   ├── DCFormaCalc.Application/      # Use-case services, DTOs, abstractions
│   └── DCFormaCalc.Infrastructure/   # EF Core, PostgreSQL (Npgsql), Identity, JWT
├── tests/
│   ├── DCFormaCalc.Domain.Tests/     # Domain unit tests (xUnit)
│   └── DCFormaCalc.Application.Tests/# Application unit tests (xUnit)
├── docs/                             # Architecture, DB, Setup, Roadmap, ADR documentation
├── docker/                           # Local PostgreSQL Docker Compose configuration
├── Directory.Build.props
├── DCFormaCalc.sln
└── README.md
```

## Technology Stack

- **Runtime & SDK:** .NET 10 LTS (`10.0.400`)
- **Mobile:** .NET MAUI (`10.0.20`), CommunityToolkit.Mvvm (`8.4.2`), Android first (`net10.0-android`)
- **Backend:** ASP.NET Core Web API, Entity Framework Core, ASP.NET Core Identity + JWT Bearer
- **Database:** PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Testing:** xUnit

## Documentation

- [Architecture](docs/ARCHITECTURE.md)
- [Database & Ownership Strategy](docs/DATABASE.md)
- [Development Setup](docs/DEVELOPMENT_SETUP.md)
- [Roadmap](docs/ROADMAP.md)
- [Technical Decisions](docs/TECHNICAL_DECISIONS.md)
