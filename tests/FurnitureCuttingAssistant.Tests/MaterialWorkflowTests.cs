using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Data.Seed;
using FurnitureCuttingAssistant.Features.Materials;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class MaterialWorkflowTests
{
    [Theory]
    [InlineData(MaterialType.Chipboard, "Iverica")]
    [InlineData(MaterialType.Worktop, "Radna ploča")]
    [InlineData(MaterialType.HdfHardboard, "HDF / Lesonit")]
    [InlineData(MaterialType.Mdf, "MDF")]
    [InlineData(MaterialType.Other, "Ostalo")]
    public void Material_type_has_Serbian_presentation(MaterialType type, string expected) => Assert.Equal(expected, MaterialPresentation.TypeName(type));

    [Theory]
    [InlineData("18,5", 18.5)]
    [InlineData("18.5", 18.5)]
    [InlineData("3", 3)]
    public void Thickness_parser_accepts_comma_and_dot(string input, decimal expected)
    {
        Assert.True(MaterialPresentation.TryParseThickness(input, out var actual));
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Thickness_format_preserves_meaningful_decimals()
    {
        Assert.Equal("18 mm", MaterialPresentation.Thickness(18m));
        Assert.Equal("18,5 mm", MaterialPresentation.Thickness(18.5m));
        Assert.Equal("0,8 mm", MaterialPresentation.Thickness(.8m));
    }

    [Fact]
    public async Task Real_sqlite_material_workflow_survives_reopen_and_removal_keeps_global_material()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fca-phase9-{Guid.NewGuid():N}.db3");
        try
        {
            var first = CreateDatabase(path); await first.InitializeAsync(); await new CatalogSeedService(first).SeedAsync();
            var projects = new ProjectRepository(first); var materials = new MaterialRepository(first);
            var projectService = new ProjectService(projects, new FurnitureElementRepository(first));
            var materialService = new MaterialService(materials, projects);
            var project = (await projectService.CreateProjectAsync(new Project { Name = "Test projekat" })).Value!;
            var custom = (await materialService.CreateMaterialAsync(new Material { Name = "Maslinasto zelena", Code = "U604", Type = MaterialType.Chipboard, Thickness = 18.5m, IsCustom = true })).Value!;
            Assert.True((await materialService.AddMaterialToProjectAsync(project.Id, custom.Id)).IsSuccess);
            Assert.Equal(ApplicationErrorCode.Conflict, (await materialService.AddMaterialToProjectAsync(project.Id, custom.Id)).ErrorCode);
            Assert.Single(await materialService.GetProjectMaterialsAsync(project.Id));
            await (await first.GetConnectionAsync()).CloseAsync();

            var reopened = CreateDatabase(path); await reopened.InitializeAsync();
            var reopenedMaterials = new MaterialRepository(reopened); var reopenedService = new MaterialService(reopenedMaterials, new ProjectRepository(reopened));
            Assert.Contains(await reopenedService.GetProjectMaterialsAsync(project.Id), x => x.Id == custom.Id);
            Assert.True((await reopenedService.RemoveMaterialFromProjectAsync(project.Id, custom.Id)).IsSuccess);
            Assert.Empty(await reopenedService.GetProjectMaterialsAsync(project.Id));
            Assert.Equal(custom.Id, (await reopenedService.GetMaterialAsync(custom.Id))!.Id);
            Assert.Contains(await reopenedService.GetActiveMaterialsAsync(), x => x.Id == CatalogSeedData.K110SmWhiteChipboardId);
            await reopenedService.DeactivateMaterialAsync(custom.Id);
            Assert.DoesNotContain(await reopenedService.GetActiveMaterialsAsync(), x => x.Id == custom.Id);
            await (await reopened.GetConnectionAsync()).CloseAsync();
        }
        finally
        {
            foreach (var file in new[] { path, path + "-wal", path + "-shm" }) if (File.Exists(file)) File.Delete(file);
        }
    }

    private static DatabaseService CreateDatabase(string path) => new(path, new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
}
