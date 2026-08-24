using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ProjectOrganizationTests
{
    [Fact]
    public async Task Search_is_trimmed_partial_unicode_case_insensitive_and_scoped_to_archive()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repository = new ProjectRepository(db.Service);
        await repository.AddAsync(Project("Kuhinja Petrović", false, 3));
        await repository.AddAsync(Project("Kuhinja Jovanović", true, 2));
        await repository.AddAsync(Project("Ormar Marković", false, 1));

        Assert.Equal(2, (await repository.SearchAsync(false, null)).Count);
        Assert.Equal(2, (await repository.SearchAsync(false, "   ")).Count);
        Assert.Equal("Kuhinja Petrović", Assert.Single(await repository.SearchAsync(false, "  KUHINJA  ")).Name);
        Assert.Equal("Kuhinja Jovanović", Assert.Single(await repository.SearchAsync(true, "kuhinja")).Name);
        Assert.Equal("Ormar Marković", Assert.Single(await repository.SearchAsync(false, "MARKOVIĆ")).Name);
        Assert.Empty(await repository.SearchAsync(false, "Jovan"));
        Assert.Equal(2, (await repository.SearchAsync(false, "")).Count);
    }

    [Fact]
    public async Task Archive_changes_only_state_and_survives_reopen_with_note_and_graph()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fca-organize-{Guid.NewGuid():N}.db3");
        try
        {
            var db = Database(path); await db.InitializeAsync();
            var projects = new ProjectRepository(db); var project = Project("Kuhinja Petrović", false, 1);
            project.Note = "  Proveriti meru zida pre krojenja.  ";
            var service = new ProjectService(projects, new FurnitureElementRepository(db));
            Assert.True((await service.CreateProjectAsync(project)).IsSuccess);
            var material = new Material { Name = "Bela", Thickness = 18, IsActive = true };
            await new MaterialRepository(db).AddAsync(material);
            var element = new FurnitureElement { ProjectId = project.Id, Name = "Donji element", Width = 600, Height = 720, Depth = 560 };
            await new FurnitureElementRepository(db).AddAsync(element);
            var part = new Part { FurnitureElementId = element.Id, Name = "Stranica", Quantity = 2, Length = 720, Width = 560, MaterialId = material.Id };
            var parts = new PartRepository(db); await parts.AddAsync(part);
            var edgeBand = new EdgeBand { Name = "ABS Bela", Thickness = 1, IsActive = true };
            await new EdgeBandRepository(db).AddAsync(edgeBand); await parts.SetEdgeBandAsync(part.Id, EdgeSide.Left, edgeBand.Id);
            var before = await new ProjectProductionSummaryService(new FinalPartsListRepository(db)).GetAsync(project.Id);
            var persistedBeforeArchive = (await projects.GetByIdAsync(project.Id))!;
            var created = persistedBeforeArchive.CreatedAt; var updated = persistedBeforeArchive.UpdatedAt;

            Assert.True((await service.SetArchivedAsync(project.Id, true)).IsSuccess);
            Assert.Empty(await projects.SearchAsync(false, null));
            Assert.Single(await projects.SearchAsync(true, null));
            var archived = (await projects.GetByIdAsync(project.Id))!;
            Assert.Equal(created, archived.CreatedAt); Assert.Equal(updated, archived.UpdatedAt);
            Assert.Equal("Proveriti meru zida pre krojenja.", archived.Note);
            var afterArchive = await new ProjectProductionSummaryService(new FinalPartsListRepository(db)).GetAsync(project.Id);
            Assert.Equal(before!.Materials, afterArchive!.Materials); Assert.Equal(before.EdgeBands, afterArchive.EdgeBands);
            var finalList = (await new FinalPartsListService(new FinalPartsListRepository(db)).ComposeAsync(project.Id))!;
            Assert.Equal(archived.Note, finalList.ProjectNote);
            var pdfDirectory = Path.Combine(Path.GetTempPath(), $"fca-archive-pdf-{Guid.NewGuid():N}");
            var pdf = await new PdfExportService(_ => File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "OpenSans-Regular.ttf")))
                .ExportAsync(finalList, afterArchive, new DocumentProfile("Radionica", PdfMeasurementUnit.Millimetres), pdfDirectory);
            Assert.True(new FileInfo(pdf).Length > 500); Directory.Delete(pdfDirectory, true);

            await (await db.GetConnectionAsync()).CloseAsync(); db = Database(path); await db.InitializeAsync();
            projects = new ProjectRepository(db); archived = (await projects.GetByIdAsync(project.Id))!;
            Assert.True(archived.IsArchived); Assert.Equal("Proveriti meru zida pre krojenja.", archived.Note);
            Assert.Single(await new FurnitureElementRepository(db).GetByProjectIdAsync(project.Id));
            var reopenedPart = Assert.Single(await new PartRepository(db).GetByElementIdAsync(element.Id));
            Assert.Equal(edgeBand.Id, Assert.Single(reopenedPart.EdgeBandAssignments).EdgeBandId);
            service = new ProjectService(projects, new FurnitureElementRepository(db));
            Assert.True((await service.SetArchivedAsync(project.Id, false)).IsSuccess);
            Assert.Single(await projects.SearchAsync(false, null)); Assert.Empty(await projects.SearchAsync(true, null));
            await (await db.GetConnectionAsync()).CloseAsync();
        }
        finally { DeleteDatabase(path); }
    }

    [Fact]
    public async Task Notes_can_be_saved_edited_cleared_and_empty_is_normalized()
    {
        await using var db = await TestDatabase.CreateAsync();
        var repository = new ProjectRepository(db.Service); var service = new ProjectService(repository, new FurnitureElementRepository(db.Service));
        var project = Project("Napomene", false, 1); project.Note = "   ";
        await service.CreateProjectAsync(project); Assert.Null((await repository.GetByIdAsync(project.Id))!.Note);
        await service.UpdateProjectAsync(project.Id, new Project { Name = project.Name, Note = " Prva " });
        Assert.Equal("Prva", (await repository.GetByIdAsync(project.Id))!.Note);
        await service.UpdateProjectAsync(project.Id, new Project { Name = project.Name, Note = "Druga" });
        Assert.Equal("Druga", (await repository.GetByIdAsync(project.Id))!.Note);
        await service.UpdateProjectAsync(project.Id, new Project { Name = project.Name, Note = "\r\n " });
        Assert.Null((await repository.GetByIdAsync(project.Id))!.Note);
        Assert.Null((await new FinalPartsListService(new FinalPartsListRepository(db.Service)).ComposeAsync(project.Id))!.ProjectNote);
    }

    [Fact]
    public async Task Migration_defaults_existing_project_to_active_without_losing_relations()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fca-migrate-archive-{Guid.NewGuid():N}.db3");
        try
        {
            var old = new DatabaseService(path, new MigrationRunner([new Migration001InitialSchema()]), NullLogger<DatabaseService>.Instance);
            await old.InitializeAsync(); var c = await old.GetConnectionAsync();
            const string time = "2026-08-24T10:00:00.000Z";
            await c.ExecuteAsync("INSERT INTO projects(id,name,note,created_at,updated_at) VALUES(?,?,?,?,?)", "11111111-1111-1111-1111-111111111111", "Stari", "Sačuvaj", time, time);
            await c.ExecuteAsync("INSERT INTO furniture_elements(id,project_id,name,sort_order,created_at,updated_at) VALUES(?,?,?,?,?,?)", "22222222-2222-2222-2222-222222222222", "11111111-1111-1111-1111-111111111111", "Element", 0, time, time);
            await c.CloseAsync();
            var migrated = Database(path); await migrated.InitializeAsync();
            var project = (await new ProjectRepository(migrated).GetAllAsync()).Single();
            Assert.False(project.IsArchived); Assert.Equal("Sačuvaj", project.Note);
            Assert.Single(await new FurnitureElementRepository(migrated).GetByProjectIdAsync(project.Id));
            await (await migrated.GetConnectionAsync()).CloseAsync();
        }
        finally { DeleteDatabase(path); }
    }

    private static Project Project(string name, bool archived, int order) => new() { Name = name, IsArchived = archived, CreatedAt = DateTimeOffset.UtcNow.AddDays(-order), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-order) };
    private static DatabaseService Database(string path) => new(path, new MigrationRunner([new Migration001InitialSchema(), new Migration002OptionalElementDepth(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
    private static void DeleteDatabase(string path) { foreach (var file in new[] { path, path + "-wal", path + "-shm" }) try { if (File.Exists(file)) File.Delete(file); } catch (IOException) { } }

    private sealed class TestDatabase(string path, DatabaseService service) : IAsyncDisposable
    {
        public DatabaseService Service { get; } = service;
        public static async Task<TestDatabase> CreateAsync() { var path = Path.Combine(Path.GetTempPath(), $"fca-organize-{Guid.NewGuid():N}.db3"); var service = Database(path); await service.InitializeAsync(); return new(path, service); }
        public async ValueTask DisposeAsync() { await (await Service.GetConnectionAsync()).CloseAsync(); DeleteDatabase(path); }
    }
}
