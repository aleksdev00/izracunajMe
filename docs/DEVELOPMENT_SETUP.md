# DCFormaCalc Development Setup

## Prerequisites

### 1. .NET SDK & Workloads
- **.NET SDK:** `10.0.400` (.NET 10 LTS)
- **MAUI Workloads:** `maui-android` (`10.0.20/10.0.100`), `android` (`36.1.69/10.0.100`)

Verify installed SDKs and workloads:
```powershell
dotnet --info
dotnet workload list
```

### 2. Android Development Prerequisites
- **JDK:** Microsoft OpenJDK 21 (`C:\Program Files\Microsoft\jdk-21.0.12.101-hotspot\`)
- **Android SDK:** Installed at `%LOCALAPPDATA%\Android\Sdk` (`C:\Users\aleks\AppData\Local\Android\Sdk`) with `build-tools`, `cmdline-tools`, `platform-tools`, `platforms`, and `licenses` (auto-detected by .NET MAUI Android builds without custom MSBuild properties).
- **Android CLI (Optional):** Installed at `%USERPROFILE%\.android\bin\android-cli.exe` (`1.1.17205650`).

### 3. PostgreSQL
PostgreSQL is not installed locally in the current environment. Choose one option:

- **Option A — Docker (Recommended for local dev):**
  Install Docker Desktop, copy `docker/.env.example` to `docker/.env`, set a local password, and start PostgreSQL:
  ```powershell
  docker compose -f docker/docker-compose.yml --env-file docker/.env up -d
  ```
- **Option B — Native PostgreSQL 16/17 on Windows:**
  Install PostgreSQL locally on port `5432` and create the `dcformacalc` database.

### 4. EF Core CLI Tool (Optional for Migrations)
Install `dotnet-ef` globally if you plan to run EF Core migrations from the CLI:
```powershell
dotnet tool install --global dotnet-ef
```

## Configure API Secrets (Development)

Never place passwords or JWT signing keys in `appsettings.json`. Use `.NET User Secrets`:

```powershell
dotnet user-secrets --project src/DCFormaCalc.API set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=dcformacalc;Username=dcformacalc_dev;Password=YOUR_LOCAL_PASSWORD"
dotnet user-secrets --project src/DCFormaCalc.API set "Jwt:SigningKey" "REPLACE_WITH_AT_LEAST_32_CHARACTER_RANDOM_SECRET_KEY"
```

## Running & Building

### Build Backend & Tests
```powershell
dotnet build src/DCFormaCalc.API/DCFormaCalc.API.csproj
dotnet test tests/DCFormaCalc.Domain.Tests/DCFormaCalc.Domain.Tests.csproj
dotnet test tests/DCFormaCalc.Application.Tests/DCFormaCalc.Application.Tests.csproj
```

### Run the API
```powershell
dotnet run --project src/DCFormaCalc.API
```
- Swagger UI (Development): `http://localhost:5200/swagger`
- Liveness endpoint: `http://localhost:5200/health`
- PostgreSQL readiness endpoint: `http://localhost:5200/health/ready`

### Build & Run Mobile (Android)
In `src/DCFormaCalc.Mobile/appsettings.Development.json`, the default endpoint `http://10.0.2.2:5200` routes Android emulator traffic to the host machine's `localhost:5200`. For physical devices over USB/Wi-Fi, update `BaseUrl` to your machine's LAN IP or configure `adb reverse tcp:5200 tcp:5200`.

```powershell
dotnet build src/DCFormaCalc.Mobile/DCFormaCalc.Mobile.csproj -f net10.0-android
```
