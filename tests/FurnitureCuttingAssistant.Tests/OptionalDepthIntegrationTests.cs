using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;
using FurnitureCuttingAssistant.Services;
using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Tests;

public sealed class OptionalDepthIntegrationTests
{
    [Fact]
    public async Task NullAndNumericDepthRoundTripAcrossDatabaseReopenAndPartsStayIndependent()
    {
        var path = TempPath();
        try
        {
            var database = Db(path);
            await database.InitializeAsync();
            var project = new Project { Name = "Kuhinja" };
            await new ProjectRepository(database).AddAsync(project);
            var withoutDepth = new FurnitureElement { ProjectId = project.Id, Name = "Panel", Width = 600, Height = 700 };
            var withDepth = new FurnitureElement { ProjectId = project.Id, Name = "Element", Width = 600, Height = 700, Depth = 300 };
            var elements = new FurnitureElementRepository(database);
            await elements.AddAsync(withoutDepth); await elements.AddAsync(withDepth);
            var material = new Material { Name = "Bela", Thickness = 18 };
            await new MaterialRepository(database).AddAsync(material);
            var band = new EdgeBand { Name = "ABS Bela", Thickness = .8m };
            await new EdgeBandRepository(database).AddAsync(band);
            var part = new Part { FurnitureElementId = withoutDepth.Id, Name = "Polica", Quantity = 2, Length = 564, Width = 280, MaterialId = material.Id,
                EdgeBandAssignments = [new EdgeBandAssignment { PartId = Guid.Empty, Side = EdgeSide.Top, EdgeBandId = band.Id }] };
            part.EdgeBandAssignments[0].PartId = part.Id;
            await new PartRepository(database).AddAsync(part);
            var finalList = await new FinalPartsListService(new FinalPartsListRepository(database)).ComposeAsync(project.Id);
            Assert.NotNull(finalList);
            var pdfDirectory = Path.Combine(Path.GetTempPath(), $"depth-pdf-{Guid.NewGuid():N}");
            var summary = await new ProjectProductionSummaryService(new FinalPartsListRepository(database)).GetAsync(project.Id);
            var pdf = await new PdfExportService(_ => File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "OpenSans-Regular.ttf"))).ExportAsync(
                finalList!, summary!, new DocumentProfile("Radionica", PdfMeasurementUnit.Centimetres), pdfDirectory);
            Assert.True(new FileInfo(pdf).Length > 500);
            withoutDepth.Depth = null;
            await elements.UpdateAsync(withoutDepth);
            await (await database.GetConnectionAsync()).CloseAsync();

            var reopened = Db(path);
            await reopened.InitializeAsync();
            Assert.Null((await new FurnitureElementRepository(reopened).GetByIdAsync(withoutDepth.Id))!.Depth);
            Assert.Equal(300, (await new FurnitureElementRepository(reopened).GetByIdAsync(withDepth.Id))!.Depth);
            var persistedPart = await new PartRepository(reopened).GetByIdAsync(part.Id);
            Assert.Equal((564m, 280m), (persistedPart!.Length, persistedPart.Width));
            Assert.Single(persistedPart.EdgeBandAssignments);
            await (await reopened.GetConnectionAsync()).CloseAsync();
            Directory.Delete(pdfDirectory, true);
        }
        finally { Delete(path); }
    }

    [Fact]
    public async Task Migration002MakesLegacyDepthNullableWithoutLosingRows()
    {
        var path = TempPath();
        try
        {
            var connection = new SQLiteAsyncConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create);
            await connection.ExecuteAsync("CREATE TABLE schema_migrations (version INTEGER PRIMARY KEY, applied_at TEXT NOT NULL)");
            await connection.ExecuteAsync("INSERT INTO schema_migrations VALUES (1, 'now')");
            await connection.ExecuteAsync("CREATE TABLE projects (id TEXT PRIMARY KEY NOT NULL, name TEXT NOT NULL)");
            await connection.ExecuteAsync("CREATE TABLE furniture_elements (id TEXT PRIMARY KEY NOT NULL, project_id TEXT NOT NULL, name TEXT NOT NULL, width_mm NUMERIC NULL, height_mm NUMERIC NULL, depth_mm NUMERIC NOT NULL, note TEXT NULL, sort_order INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL, updated_at TEXT NOT NULL)");
            await connection.ExecuteAsync("INSERT INTO furniture_elements VALUES ('e','p','Legacy',600,700,300,NULL,0,'now','now')");
            await new MigrationRunner([new Migration002OptionalElementDepth()]).RunAsync(connection);
            await connection.CloseAsync();

            var reopened = new SQLiteAsyncConnection(path, SQLiteOpenFlags.ReadWrite);
            var depthColumn = (await reopened.QueryAsync<ColumnInfo>("PRAGMA table_info(furniture_elements)")).Single(x => x.Name == "depth_mm");
            Assert.Equal(0, depthColumn.NotNull);
            Assert.Equal(300m, await reopened.ExecuteScalarAsync<decimal>("SELECT depth_mm FROM furniture_elements WHERE id='e'"));
            await reopened.ExecuteAsync("UPDATE furniture_elements SET depth_mm=NULL WHERE id='e'");
            Assert.Null(await reopened.ExecuteScalarAsync<decimal?>("SELECT depth_mm FROM furniture_elements WHERE id='e'"));
            await reopened.CloseAsync();
        }
        finally { Delete(path); }
    }

    private static DatabaseService Db(string path) => new(path, new MigrationRunner([new Migration001InitialSchema(), new Migration002OptionalElementDepth(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
    private static string TempPath() => Path.Combine(Path.GetTempPath(), $"depth-{Guid.NewGuid():N}.db3");
    private static void Delete(string path) { foreach (var suffix in new[] { "", "-wal", "-shm" }) if (File.Exists(path + suffix)) File.Delete(path + suffix); }
    private sealed class ColumnInfo { [Column("name")] public string Name { get; set; } = ""; [Column("notnull")] public int NotNull { get; set; } }
}
