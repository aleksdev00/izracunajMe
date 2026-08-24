using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Data.Seed;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class CatalogSeedIntegrationTests
{
    [Fact]
    public async Task FreshDatabaseSeedsVersionedCatalogWithStableIdsAndNoManufacturingGraph()
    {
        await using var db = await SeedDatabase.CreateAsync();
        var connection = await db.Service.GetConnectionAsync();
        Assert.Null(await connection.ExecuteScalarAsync<string?>("SELECT value FROM app_settings WHERE key=?", CatalogSeedData.VersionSettingKey));

        await new CatalogSeedService(db.Service).SeedAsync();

        var materials = await new MaterialRepository(db.Service).GetAllActiveAsync();
        var bands = await new EdgeBandRepository(db.Service).GetAllActiveAsync();
        Assert.Equal(2, materials.Count);
        Assert.Equal(2, bands.Count);
        Assert.Contains(materials, x => x.Id == CatalogSeedData.K110SmWhiteChipboardId && x.Name == "K110SM Bela" && x.Code == "K110SM" && x.Supplier == "Artinvest" && x.Type == MaterialType.Chipboard && x.Thickness == 18m);
        Assert.Contains(materials, x => x.Id == CatalogSeedData.WhiteHdfId && x.Name == "Beli HDF" && x.Code is null && x.Supplier is null && x.Type == MaterialType.HdfHardboard && x.Thickness == 3m);
        Assert.Contains(bands, x => x.Id == CatalogSeedData.WhiteAbs08Id && x.Name == "ABS Bela 0.8 mm" && x.Type == EdgeBandType.Abs && x.Thickness == 0.8m);
        Assert.Contains(bands, x => x.Id == CatalogSeedData.WhiteAbs20Id && x.Name == "ABS Bela 2.0 mm" && x.Type == EdgeBandType.Abs && x.Thickness == 2m);
        Assert.All(materials, x => Assert.False(x.IsCustom));
        Assert.All(bands, x => Assert.False(x.IsCustom));
        Assert.Equal("1", await connection.ExecuteScalarAsync<string>("SELECT value FROM app_settings WHERE key=?", CatalogSeedData.VersionSettingKey));
        foreach (var table in new[] { "projects", "furniture_elements", "parts", "project_materials", "edge_band_assignments" })
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table}"));
    }

    [Fact]
    public async Task SecondSeedIsIdempotentAndPreservesCustomAndInactiveRows()
    {
        await using var db = await SeedDatabase.CreateAsync();
        var materialRepository = new MaterialRepository(db.Service);
        var edgeRepository = new EdgeBandRepository(db.Service);
        var customMaterial = new Material { Name = "Moj materijal", Code = "MOJ-1", Type = MaterialType.Mdf, Thickness = 16m, Manufacturer = "Korisnik", Supplier = "Lokalno", IsCustom = true };
        var customBand = new EdgeBand { Name = "Moj kant", Code = "K-1", Type = EdgeBandType.Pvc, Thickness = 1m, Manufacturer = "Korisnik", Supplier = "Lokalno", IsCustom = true };
        await materialRepository.AddAsync(customMaterial);
        await edgeRepository.AddAsync(customBand);
        var seed = new CatalogSeedService(db.Service);
        await seed.SeedAsync();
        await materialRepository.DeactivateAsync(CatalogSeedData.K110SmWhiteChipboardId);
        await seed.SeedAsync();

        var connection = await db.Service.GetConnectionAsync();
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM materials"));
        Assert.Equal(3, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM edge_bands"));
        var preservedMaterial = await materialRepository.GetByIdAsync(customMaterial.Id);
        var preservedBand = await edgeRepository.GetByIdAsync(customBand.Id);
        Assert.Equal(("Moj materijal", "MOJ-1", 16m, "Korisnik", "Lokalno", true), (preservedMaterial!.Name, preservedMaterial.Code, preservedMaterial.Thickness, preservedMaterial.Manufacturer, preservedMaterial.Supplier, preservedMaterial.IsCustom));
        Assert.Equal(("Moj kant", "K-1", 1m, "Korisnik", "Lokalno", true), (preservedBand!.Name, preservedBand.Code, preservedBand.Thickness, preservedBand.Manufacturer, preservedBand.Supplier, preservedBand.IsCustom));
        Assert.False((await materialRepository.GetByIdAsync(CatalogSeedData.K110SmWhiteChipboardId))!.IsActive);
    }

    [Fact]
    public async Task SeededCatalogIsSearchableThroughRepositoriesAndServices()
    {
        await using var db = await SeedDatabase.CreateAsync();
        await new CatalogSeedService(db.Service).SeedAsync();
        var materials = new MaterialRepository(db.Service);
        var bands = new EdgeBandRepository(db.Service);
        var materialService = new MaterialService(materials, new ProjectRepository(db.Service));
        var edgeService = new EdgeBandService(bands, new PartRepository(db.Service));

        Assert.Contains(await materials.SearchAsync("Beli HDF"), x => x.Id == CatalogSeedData.WhiteHdfId);
        Assert.Contains(await materialService.SearchMaterialsAsync("K110SM"), x => x.Id == CatalogSeedData.K110SmWhiteChipboardId);
        Assert.Contains(await bands.SearchAsync("0.8"), x => x.Id == CatalogSeedData.WhiteAbs08Id);
        Assert.Contains(await edgeService.SearchEdgeBandsAsync("ABS Bela"), x => x.Id == CatalogSeedData.WhiteAbs20Id);
    }

    [Fact]
    public async Task IncompatibleStableIdRollsBackAndDoesNotAdvanceVersion()
    {
        await using var db = await SeedDatabase.CreateAsync();
        var connection = await db.Service.GetConnectionAsync();
        await connection.ExecuteAsync("INSERT INTO edge_bands(id,name,type,thickness_mm,is_custom,is_active,created_at,updated_at) VALUES(?, 'User row', 'pvc', 1, 1, 1, ?, ?)", CatalogSeedData.WhiteAbs08Id.ToString("D"), Timestamp, Timestamp);

        await Assert.ThrowsAsync<InvalidDataException>(() => new CatalogSeedService(db.Service).SeedAsync());

        Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM materials"));
        Assert.Equal("User row", await connection.ExecuteScalarAsync<string>("SELECT name FROM edge_bands WHERE id=?", CatalogSeedData.WhiteAbs08Id.ToString("D")));
        Assert.Null(await connection.ExecuteScalarAsync<string?>("SELECT value FROM app_settings WHERE key=?", CatalogSeedData.VersionSettingKey));
    }

    [Fact]
    public async Task CompatiblePreexistingStableIdIsNotOverwrittenOrReactivated()
    {
        await using var db = await SeedDatabase.CreateAsync();
        var connection = await db.Service.GetConnectionAsync();
        await connection.ExecuteAsync("INSERT INTO materials(id,name,code,type,thickness_mm,supplier,is_custom,is_active,created_at,updated_at) VALUES(?, 'Korisnicki naziv', 'K110SM', 'chipboard', 18, 'Artinvest', 0, 0, ?, ?)", CatalogSeedData.K110SmWhiteChipboardId.ToString("D"), Timestamp, Timestamp);

        await new CatalogSeedService(db.Service).SeedAsync();

        var existing = await new MaterialRepository(db.Service).GetByIdAsync(CatalogSeedData.K110SmWhiteChipboardId);
        Assert.Equal("Korisnicki naziv", existing!.Name);
        Assert.False(existing.IsActive);
        Assert.Equal(2, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM materials"));
        Assert.Equal("1", await connection.ExecuteScalarAsync<string>("SELECT value FROM app_settings WHERE key=?", CatalogSeedData.VersionSettingKey));
    }

    private const string Timestamp = "2026-08-22T00:00:00.000Z";

    private sealed class SeedDatabase(string path, DatabaseService service) : IAsyncDisposable
    {
        public DatabaseService Service { get; } = service;

        public static async Task<SeedDatabase> CreateAsync()
        {
            var path = Path.Combine(Path.GetTempPath(), $"fca-seed-{Guid.NewGuid():N}.db3");
            var service = new DatabaseService(path, new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
            await service.InitializeAsync();
            return new SeedDatabase(path, service);
        }

        public async ValueTask DisposeAsync()
        {
            await (await Service.GetConnectionAsync()).CloseAsync();
            foreach (var file in new[] { path, path + "-wal", path + "-shm" })
                if (File.Exists(file)) File.Delete(file);
        }
    }
}
