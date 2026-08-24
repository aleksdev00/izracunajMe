using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ApplicationServiceIntegrationTests
{
    [Fact]
    public async Task Project_created_through_service_round_trips_through_real_sqlite()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-service-{Guid.NewGuid():N}.db3");
        var database=new DatabaseService(path,new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]),NullLogger<DatabaseService>.Instance);
        try
        {
            await database.InitializeAsync();
            var service=new ProjectService(new ProjectRepository(database),new FurnitureElementRepository(database));
            var project=new Project{Name="Service round trip",Note="persisted"};
            Assert.True((await service.CreateProjectAsync(project)).IsSuccess);
            var loaded=await service.GetProjectAsync(project.Id);
            Assert.NotNull(loaded);Assert.Equal(project.Name,loaded.Name);Assert.Equal(project.CreatedAt.ToUnixTimeMilliseconds(),loaded.CreatedAt.ToUnixTimeMilliseconds());
        }
        finally
        {
            await (await database.GetConnectionAsync()).CloseAsync();
            foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);
        }
    }

    [Fact]
    public async Task Project_create_rename_restart_and_delete_workflow_persists()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-phase8-{Guid.NewGuid():N}.db3");
        DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();
            var service=CreateService(database);var created=(await service.CreateProjectAsync(new(){Name="Kuhinja",Note="Mere"})).Value!;
            await (await database.GetConnectionAsync()).CloseAsync();

            database=CreateDatabase(path);await database.InitializeAsync();service=CreateService(database);
            var reopened=await service.GetProjectAsync(created.Id);Assert.NotNull(reopened);Assert.Equal("Mere",reopened.Note);
            Assert.True((await service.UpdateProjectAsync(created.Id,new(){Name="Kuhinja Petrović",Note=reopened.Note})).IsSuccess);
            await (await database.GetConnectionAsync()).CloseAsync();

            database=CreateDatabase(path);await database.InitializeAsync();service=CreateService(database);
            Assert.Equal("Kuhinja Petrović",(await service.GetProjectAsync(created.Id))!.Name);
            Assert.True((await service.DeleteProjectAsync(created.Id)).IsSuccess);Assert.Empty(await service.GetProjectsAsync());
        }
        finally
        {
            if(database is not null)await (await database.GetConnectionAsync()).CloseAsync();
            foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);
        }
    }

    private static DatabaseService CreateDatabase(string path)=>new(path,new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]),NullLogger<DatabaseService>.Instance);
    private static ProjectService CreateService(DatabaseService database)=>new(new ProjectRepository(database),new FurnitureElementRepository(database));
}
