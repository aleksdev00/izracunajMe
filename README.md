# Izračunaj me

Izračunaj me je Android aplikacija za pripremu precizne liste delova za nameštaj. V1 obuhvata projekte, materijale, generičke elemente i delove, ručno kantovanje i završni pregled liste delova. Aplikacija radi potpuno lokalno i ne zahteva nalog ili internet vezu.

## Tehnologije

- .NET 10 i .NET MAUI (Android)
- C# i MVVM
- SQLite u privatnom direktorijumu aplikacije
- xUnit integracioni i jedinični testovi

## Izgradnja i testiranje

Potreban je .NET 10 SDK sa instaliranim MAUI Android workload-om.

```powershell
dotnet restore
dotnet build
dotnet test
dotnet build src/FurnitureCuttingAssistant/FurnitureCuttingAssistant.csproj -c Release -f net10.0-android
```

Korisnički podaci se čuvaju u SQLite bazi unutar privatnog Android direktorijuma aplikacije (`FileSystem.AppDataDirectory`). Završna lista se izvodi iz aktuelnih podataka i ne čuva se kao zaseban snimak.

Uputstvo za trajni Android identitet, verzionisanje, ručno produkciono potpisivanje, lokalni backup/restore i beta ažuriranja nalazi se u [docs/15_PRODUCTION_DISTRIBUTION_AND_DATA_SAFETY.md](docs/15_PRODUCTION_DISTRIBUTION_AND_DATA_SAFETY.md).
