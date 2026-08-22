namespace FurnitureCuttingAssistant.Data.Seed;

public interface ICatalogSeedService
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
