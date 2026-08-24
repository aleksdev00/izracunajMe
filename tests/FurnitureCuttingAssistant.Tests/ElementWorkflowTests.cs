using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Features.Elements;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ElementWorkflowTests
{
    [Theory]
    [InlineData("600", 600)]
    [InlineData("600,5", 600.5)]
    [InlineData("600.5", 600.5)]
    public void Dimension_parser_accepts_integer_comma_and_dot(string text, decimal expected)
    {
        Assert.True(ElementPresentation.TryParseDimension(text, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Dimension_format_uses_Serbian_display_and_preserves_precision()
    {
        Assert.Equal("600 × 700 × 300 mm", ElementPresentation.Dimensions(600, 700, 300));
        Assert.Equal("600 × 700 mm", ElementPresentation.Dimensions(600, 700));
        Assert.Equal("600,5 × 700 × 300 mm", ElementPresentation.Dimensions(600.5m, 700, 300));
    }

    [Fact]
    public async Task Create_validation_generic_name_update_delete_and_sort_order_work()
    {
        var repository = new ElementFake(); var service = new FurnitureElementService(repository); var projectId = Guid.NewGuid();
        Assert.False((await service.CreateElementAsync(Valid(projectId, " "))).IsSuccess);
        Assert.False((await service.CreateElementAsync(Valid(projectId, "Bad", 0, 1, 1))).IsSuccess);
        Assert.False((await service.CreateElementAsync(Valid(projectId, "Bad", 1, -1, 1))).IsSuccess);
        Assert.False((await service.CreateElementAsync(Valid(projectId, "Bad", 1, 1, 0))).IsSuccess);

        var arbitrary = (await service.CreateElementAsync(Valid(projectId, "Specijalni deo kod zida"))).Value!;
        var second = (await service.CreateElementAsync(Valid(projectId, "Ostrvo"))).Value!;
        Assert.Equal(0, arbitrary.SortOrder); Assert.Equal(1, second.SortOrder);
        Assert.Equal("Specijalni deo kod zida", (await service.GetElementAsync(arbitrary.Id))!.Name);

        var originalId = arbitrary.Id; var originalProjectId = arbitrary.ProjectId;
        var updated = (await service.UpdateElementAsync(arbitrary.Id, Valid(Guid.NewGuid(), "Levi deo", 600.5m, 710, 320))).Value!;
        Assert.Equal(originalId, updated.Id); Assert.Equal(originalProjectId, updated.ProjectId);
        Assert.Equal(600.5m, (await service.GetElementAsync(originalId))!.Width);
        Assert.True((await service.DeleteElementAsync(originalId)).IsSuccess);
        Assert.Null(await service.GetElementAsync(originalId)); Assert.Single(await service.GetElementsAsync(projectId));
    }

    [Fact]
    public async Task Real_sqlite_element_workflow_survives_reopen_update_and_delete_without_changing_part()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fca-phase10-{Guid.NewGuid():N}.db3"); DatabaseService? database = null;
        try
        {
            database = CreateDatabase(path); await database.InitializeAsync();
            var projectService = new ProjectService(new ProjectRepository(database), new FurnitureElementRepository(database));
            var project = (await projectService.CreateProjectAsync(new Project { Name = "Projekat" })).Value!;
            var elementService = new FurnitureElementService(new FurnitureElementRepository(database));
            var element = (await elementService.CreateElementAsync(Valid(project.Id, "Specijalni deo kod zida"))).Value!;
            Assert.Equal(1, (await projectService.GetProjectSummaryAsync(project.Id))!.ElementCount);
            var material = new Material { Name = "Test", Thickness = 18 }; await new MaterialRepository(database).AddAsync(material);
            var partService = new PartService(new PartRepository(database));
            var part = (await partService.CreatePartAsync(new Part { FurnitureElementId = element.Id, Name = "Ručni deo", Quantity = 1, Length = 444, Width = 222, MaterialId = material.Id })).Value!;
            await (await database.GetConnectionAsync()).CloseAsync();

            database = CreateDatabase(path); await database.InitializeAsync(); elementService = new(new FurnitureElementRepository(database));
            var loaded = (await elementService.GetElementsAsync(project.Id)).Single(); Assert.Equal("Specijalni deo kod zida", loaded.Name);
            Assert.True((await elementService.UpdateElementAsync(loaded.Id, Valid(Guid.NewGuid(), "Izmenjen", 900, 800, 700))).IsSuccess);
            await (await database.GetConnectionAsync()).CloseAsync();

            database = CreateDatabase(path); await database.InitializeAsync(); elementService = new(new FurnitureElementRepository(database));
            var reopened = await elementService.GetElementAsync(element.Id); Assert.Equal("Izmenjen", reopened!.Name); Assert.Equal(900, reopened.Width);
            var unchangedPart = await new PartService(new PartRepository(database)).GetPartAsync(part.Id); Assert.NotNull(unchangedPart); Assert.Equal(444, unchangedPart.Length); Assert.Equal(222, unchangedPart.Width);
            Assert.True((await elementService.DeleteElementAsync(element.Id)).IsSuccess);
            var finalProjectService = new ProjectService(new ProjectRepository(database), new FurnitureElementRepository(database));
            Assert.NotNull(await finalProjectService.GetProjectAsync(project.Id));
            Assert.Equal(0, (await finalProjectService.GetProjectSummaryAsync(project.Id))!.ElementCount);
            Assert.Empty(await elementService.GetElementsAsync(project.Id));
        }
        finally
        {
            if (database is not null) await (await database.GetConnectionAsync()).CloseAsync();
            foreach (var file in new[] { path, path + "-wal", path + "-shm" }) if (File.Exists(file)) File.Delete(file);
        }
    }

    private static FurnitureElement Valid(Guid projectId, string name, decimal width = 600, decimal height = 700, decimal depth = 300) => new() { ProjectId = projectId, Name = name, Width = width, Height = height, Depth = depth };
    private static DatabaseService CreateDatabase(string path) => new(path, new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);

    private sealed class ElementFake : FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence.IFurnitureElementRepository
    {
        private readonly Dictionary<Guid, FurnitureElement> items = [];
        public Task<IReadOnlyList<FurnitureElement>> GetByProjectIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<FurnitureElement>>(items.Values.Where(x => x.ProjectId == id).OrderBy(x => x.SortOrder).ToArray());
        public Task<FurnitureElement?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(items.GetValueOrDefault(id));
        public Task AddAsync(FurnitureElement value, CancellationToken ct = default) { items[value.Id] = value; return Task.CompletedTask; }
        public Task UpdateAsync(FurnitureElement value, CancellationToken ct = default) { items[value.Id] = value; return Task.CompletedTask; }
        public Task<FurnitureElement> DuplicateAsync(Guid id, Guid newId, string name, int sort, CancellationToken ct = default) { var source=items[id]; var copy=new FurnitureElement{Id=newId,ProjectId=source.ProjectId,Name=name,Width=source.Width,Height=source.Height,Depth=source.Depth,Note=source.Note,SortOrder=sort};items[newId]=copy;return Task.FromResult(copy); }
        public Task DeleteAsync(Guid id, CancellationToken ct = default) { items.Remove(id); return Task.CompletedTask; }
    }
}
