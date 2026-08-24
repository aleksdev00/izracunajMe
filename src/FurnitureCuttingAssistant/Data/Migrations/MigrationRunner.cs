using SQLite;

namespace FurnitureCuttingAssistant.Data.Migrations;

public sealed class MigrationRunner
{
    private readonly IReadOnlyList<IDatabaseMigration> migrations;

    public MigrationRunner(IEnumerable<IDatabaseMigration> migrations)
    {
        this.migrations = migrations.OrderBy(x => x.Version).ToArray();
        if (this.migrations.Any(x => x.Version <= 0) || this.migrations.Select(x => x.Version).Distinct().Count() != this.migrations.Count)
            throw new ArgumentException("Migration versions must be unique positive integers.", nameof(migrations));
    }

    public async Task RunAsync(SQLiteAsyncConnection connection, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        cancellationToken.ThrowIfCancellationRequested();
        await connection.ExecuteAsync("CREATE TABLE IF NOT EXISTS schema_migrations (version INTEGER PRIMARY KEY, applied_at TEXT NOT NULL)").ConfigureAwait(false);
        var applied = (await connection.QueryAsync<AppliedMigration>("SELECT version FROM schema_migrations").ConfigureAwait(false))
            .Select(x => x.Version).ToHashSet();
        var newestSupported = migrations.Count == 0 ? 0 : migrations.Max(x => x.Version);
        if (applied.Any(version => version > newestSupported))
            throw new UnsupportedDatabaseVersionException(applied.Max(), newestSupported);

        foreach (var migration in migrations.Where(x => !applied.Contains(x.Version)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await connection.RunInTransactionAsync(transaction =>
            {
                migration.Apply(transaction);
                transaction.Execute("INSERT INTO schema_migrations(version, applied_at) VALUES (?, ?)", migration.Version,
                    DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture));
            }).ConfigureAwait(false);
        }
    }

    private sealed class AppliedMigration
    {
        [Column("version")]
        public int Version { get; set; }
    }
}

public sealed class UnsupportedDatabaseVersionException(int actualVersion, int supportedVersion)
    : InvalidOperationException($"Database version {actualVersion} is newer than supported version {supportedVersion}.")
{
    public int ActualVersion { get; } = actualVersion;
    public int SupportedVersion { get; } = supportedVersion;
}
