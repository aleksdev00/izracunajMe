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
        var database=new DatabaseService(path,new MigrationRunner([new Migration001InitialSchema()]),NullLogger<DatabaseService>.Instance);
        try
        {
            await database.InitializeAsync();
            var service=new ProjectService(new ProjectRepository(database));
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
}
