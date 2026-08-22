namespace FurnitureCuttingAssistant.Data.Seed;

public static class CatalogSeedData
{
    public const int CurrentVersion = 1;
    public const string VersionSettingKey = "catalog_seed_version";

    // Stable identities are part of the persisted seed contract and must never be regenerated.
    public static readonly Guid K110SmWhiteChipboardId = Guid.Parse("5a2d9201-5b89-4d54-8e68-4f46f3fa1001");
    public static readonly Guid WhiteHdfId = Guid.Parse("5a2d9201-5b89-4d54-8e68-4f46f3fa1002");
    public static readonly Guid WhiteAbs08Id = Guid.Parse("a843e219-08dc-4ce1-a493-19983bfa2001");
    public static readonly Guid WhiteAbs20Id = Guid.Parse("a843e219-08dc-4ce1-a493-19983bfa2002");

    internal const string SeedTimestamp = "2026-08-22T00:00:00.000Z";

    internal static readonly IReadOnlyList<MaterialSeed> Materials =
    [
        new(K110SmWhiteChipboardId, "K110SM Bela", "K110SM", "chipboard", 18m, null, "Artinvest"),
        new(WhiteHdfId, "Beli HDF", null, "hdf_hardboard", 3m, null, null)
    ];

    internal static readonly IReadOnlyList<EdgeBandSeed> EdgeBands =
    [
        new(WhiteAbs08Id, "ABS Bela 0.8 mm", null, "abs", 0.8m, null, null),
        new(WhiteAbs20Id, "ABS Bela 2.0 mm", null, "abs", 2.0m, null, null)
    ];

    internal sealed record MaterialSeed(Guid Id, string Name, string? Code, string Type, decimal Thickness, string? Manufacturer, string? Supplier);
    internal sealed record EdgeBandSeed(Guid Id, string Name, string? Code, string Type, decimal Thickness, string? Manufacturer, string? Supplier);
}
