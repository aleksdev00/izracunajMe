using System.Globalization;
using FurnitureCuttingAssistant.Data.Database;
using SQLite;

namespace FurnitureCuttingAssistant.Data.Seed;

public sealed class CatalogSeedService(IDatabaseService database) : ICatalogSeedService
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var connection = await database.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var rawVersion = await connection.ExecuteScalarAsync<string?>(
            "SELECT value FROM app_settings WHERE key = ?", CatalogSeedData.VersionSettingKey).ConfigureAwait(false);
        var version = ParseVersion(rawVersion);
        if (version >= CatalogSeedData.CurrentVersion) return;

        cancellationToken.ThrowIfCancellationRequested();
        await database.RunInTransactionAsync(transaction => ApplyVersion1(transaction), cancellationToken).ConfigureAwait(false);
    }

    private static int ParseVersion(string? value)
    {
        if (value is null) return 0;
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version) || version < 0)
            throw new InvalidDataException($"Invalid {CatalogSeedData.VersionSettingKey} value '{value}'.");
        return version;
    }

    private static void ApplyVersion1(SQLiteConnection transaction)
    {
        foreach (var seed in CatalogSeedData.Materials)
        {
            var id = seed.Id.ToString("D", CultureInfo.InvariantCulture);
            var existing = transaction.Query<CatalogRow>("SELECT id, type, thickness_mm, is_custom FROM materials WHERE id = ?", id).SingleOrDefault();
            if (existing is null)
            {
                transaction.Execute("INSERT INTO materials(id,name,code,type,thickness_mm,manufacturer,supplier,is_custom,is_active,created_at,updated_at) VALUES(?,?,?,?,?,?,?,0,1,?,?)",
                    id, seed.Name, seed.Code, seed.Type, seed.Thickness, seed.Manufacturer, seed.Supplier, CatalogSeedData.SeedTimestamp, CatalogSeedData.SeedTimestamp);
            }
            else
            {
                EnsureCompatible(existing, seed.Type, seed.Thickness, "Material");
            }
        }

        foreach (var seed in CatalogSeedData.EdgeBands)
        {
            var id = seed.Id.ToString("D", CultureInfo.InvariantCulture);
            var existing = transaction.Query<CatalogRow>("SELECT id, type, thickness_mm, is_custom FROM edge_bands WHERE id = ?", id).SingleOrDefault();
            if (existing is null)
            {
                transaction.Execute("INSERT INTO edge_bands(id,name,code,type,thickness_mm,manufacturer,supplier,is_custom,is_active,created_at,updated_at) VALUES(?,?,?,?,?,?,?,0,1,?,?)",
                    id, seed.Name, seed.Code, seed.Type, seed.Thickness, seed.Manufacturer, seed.Supplier, CatalogSeedData.SeedTimestamp, CatalogSeedData.SeedTimestamp);
            }
            else
            {
                EnsureCompatible(existing, seed.Type, seed.Thickness, "EdgeBand");
            }
        }

        transaction.Execute("INSERT OR REPLACE INTO app_settings(key,value) VALUES(?,?)",
            CatalogSeedData.VersionSettingKey, CatalogSeedData.CurrentVersion.ToString(CultureInfo.InvariantCulture));
    }

    private static void EnsureCompatible(CatalogRow existing, string expectedType, decimal expectedThickness, string entity)
    {
        if (existing.IsCustom != 0 || existing.Type != expectedType || existing.Thickness != expectedThickness)
            throw new InvalidDataException($"{entity} seed ID '{existing.Id}' is already occupied by an incompatible row.");
    }

    private sealed class CatalogRow
    {
        [Column("id")] public string Id { get; set; } = string.Empty;
        [Column("type")] public string Type { get; set; } = string.Empty;
        [Column("thickness_mm")] public decimal Thickness { get; set; }
        [Column("is_custom")] public int IsCustom { get; set; }
    }
}
