using System.IO.Compression;
using System.Text.Json;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Services.Backup;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace FurnitureCuttingAssistant.Tests;

public sealed class BackupRestoreTests
{
    [Fact]
    public async Task Backup_contains_reopenable_database_and_distinct_metadata_versions_without_changing_live_data()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.InsertGraphAsync("original");
        var before = await fixture.CountsAsync();
        var created = new DateTimeOffset(2026, 8, 23, 12, 34, 0, TimeSpan.Zero);
        var backup = await fixture.Backups.CreateBackupAsync("1.0.0", created);

        using var archive = ZipFile.OpenRead(backup);
        Assert.NotNull(archive.GetEntry(BackupService.DatabaseEntryName));
        var metadataEntry = Assert.IsType<ZipArchiveEntry>(archive.GetEntry(BackupService.MetadataEntryName));
        await using var stream = metadataEntry.Open();
        var metadata = await JsonSerializer.DeserializeAsync<BackupMetadata>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(BackupService.CurrentFormatVersion, metadata!.BackupFormatVersion);
        Assert.Equal("1.0.0", metadata.AppVersion);
        Assert.Equal(3, metadata.DatabaseMigrationVersion);
        Assert.Equal(created, metadata.CreatedAtUtc);
        Assert.Equal(before, await fixture.CountsAsync());
        var validated = await fixture.Backups.ValidateAsync(backup);
        Assert.True(File.Exists(validated.ExtractedDatabasePath));
        File.Delete(validated.ExtractedDatabasePath);
    }

    [Fact]
    public async Task Valid_restore_replaces_modified_graph_and_survives_database_reopen()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.InsertGraphAsync("saved");
        var expected = await fixture.CountsAsync();
        var backup = await fixture.Backups.CreateBackupAsync("1.0.0");
        await (await fixture.Database.GetConnectionAsync()).ExecuteAsync("DELETE FROM projects");
        Assert.Equal(0, (await fixture.CountsAsync()).Projects);

        await fixture.Backups.RestoreAsync(backup);
        Assert.Equal(expected, await fixture.CountsAsync());
        var connection = await fixture.Database.GetConnectionAsync();
        Assert.Equal("saved", await connection.ExecuteScalarAsync<string>("SELECT name FROM projects LIMIT 1"));
        Assert.Equal("element", await connection.ExecuteScalarAsync<string>("SELECT name FROM furniture_elements LIMIT 1"));
        Assert.Equal("part", await connection.ExecuteScalarAsync<string>("SELECT name FROM parts LIMIT 1"));
        Assert.Equal("material", await connection.ExecuteScalarAsync<string>("SELECT name FROM materials WHERE id='material'"));
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM edge_band_assignments"));
    }

    [Fact]
    public async Task Active_WAL_is_included_in_snapshot_and_live_sidecars_do_not_enter_archive()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.InsertGraphAsync("wal-data");
        var connection = await fixture.Database.GetConnectionAsync();
        await connection.ExecuteAsync("INSERT INTO app_settings(key,value) VALUES ('wal-proof','committed')");
        var backup = await fixture.Backups.CreateBackupAsync("1.0.0");
        using var archive = ZipFile.OpenRead(backup);
        Assert.DoesNotContain(archive.Entries, x => x.FullName.EndsWith("-wal") || x.FullName.EndsWith("-shm"));
        var validated = await fixture.Backups.ValidateAsync(backup);
        var restored = new SQLiteAsyncConnection(validated.ExtractedDatabasePath, SQLiteOpenFlags.ReadOnly);
        Assert.Equal("committed", await restored.ExecuteScalarAsync<string>("SELECT value FROM app_settings WHERE key='wal-proof'"));
        await restored.CloseAsync();
        File.Delete(validated.ExtractedDatabasePath);
    }

    [Fact]
    public async Task Invalid_zip_is_rejected_without_data_loss()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.InsertGraphAsync("keep");
        var invalid = Path.Combine(fixture.Directory, "invalid.zip");
        await File.WriteAllTextAsync(invalid, "not a zip");
        await Assert.ThrowsAsync<InvalidBackupException>(() => fixture.Backups.RestoreAsync(invalid));
        Assert.Equal("keep", await (await fixture.Database.GetConnectionAsync()).ExecuteScalarAsync<string>("SELECT name FROM projects"));
    }

    [Fact]
    public async Task Missing_metadata_and_unsupported_format_are_rejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var missing = Path.Combine(fixture.Directory, "missing.zip");
        using (var archive = ZipFile.Open(missing, ZipArchiveMode.Create)) archive.CreateEntry(BackupService.DatabaseEntryName);
        await Assert.ThrowsAsync<InvalidBackupException>(() => fixture.Backups.ValidateAsync(missing));

        var unsupported = Path.Combine(fixture.Directory, "unsupported.zip");
        using (var archive = ZipFile.Open(unsupported, ZipArchiveMode.Create))
        {
            var entry = archive.CreateEntry(BackupService.MetadataEntryName);
            await using var writer = new StreamWriter(entry.Open());
            await writer.WriteAsync("{\"backupFormatVersion\":99,\"appVersion\":\"1.0.0\",\"createdAtUtc\":\"2026-08-23T00:00:00Z\",\"databaseMigrationVersion\":1}");
        }
        await Assert.ThrowsAsync<InvalidBackupException>(() => fixture.Backups.ValidateAsync(unsupported));
    }

    [Fact]
    public async Task Restore_removes_stale_WAL_and_SHM_sidecars()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.InsertGraphAsync("saved");
        var backup = await fixture.Backups.CreateBackupAsync("1.0.0");
        await (await fixture.Database.GetConnectionAsync()).CloseAsync();
        await File.WriteAllTextAsync(fixture.Database.DatabasePath + "-wal", "stale");
        await File.WriteAllTextAsync(fixture.Database.DatabasePath + "-shm", "stale");
        await fixture.Backups.RestoreAsync(backup);
        Assert.Equal("saved", await (await fixture.Database.GetConnectionAsync()).ExecuteScalarAsync<string>("SELECT name FROM projects"));
    }

    [Fact]
    public async Task Failed_replacement_preserves_the_current_database()
    {
        await using var fixture = await Fixture.CreateAsync();
        await fixture.InsertGraphAsync("preserved");
        var backup = await fixture.Backups.CreateBackupAsync("1.0.0");
        var failing = new BackupService(new FailingReplacementDatabase(fixture.Database), fixture.Directory, NullLogger<BackupService>.Instance);
        await Assert.ThrowsAsync<IOException>(() => failing.RestoreAsync(backup));
        Assert.Equal("preserved", await (await fixture.Database.GetConnectionAsync()).ExecuteScalarAsync<string>("SELECT name FROM projects"));
    }

    private sealed class FailingReplacementDatabase(IDatabaseService inner) : IDatabaseService
    {
        public string DatabasePath => inner.DatabasePath;
        public Task InitializeAsync(CancellationToken cancellationToken = default) => inner.InitializeAsync(cancellationToken);
        public Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default) => inner.GetConnectionAsync(cancellationToken);
        public Task RunInTransactionAsync(Action<SQLiteConnection> operation, CancellationToken cancellationToken = default) => inner.RunInTransactionAsync(operation, cancellationToken);
        public Task CreateConsistentSnapshotAsync(string destinationPath, CancellationToken cancellationToken = default) => inner.CreateConsistentSnapshotAsync(destinationPath, cancellationToken);
        public Task ReplaceDatabaseAsync(string validatedDatabasePath, CancellationToken cancellationToken = default) => Task.FromException(new IOException("Simulated replacement failure."));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private Fixture(string directory, DatabaseService database, BackupService backups) { Directory = directory; Database = database; Backups = backups; }
        public string Directory { get; }
        public DatabaseService Database { get; }
        public BackupService Backups { get; }
        public static async Task<Fixture> CreateAsync()
        {
            var directory = Path.Combine(Path.GetTempPath(), $"fca-backup-{Guid.NewGuid():N}");
            System.IO.Directory.CreateDirectory(directory);
            var database = new DatabaseService(Path.Combine(directory, DatabaseConstants.FileName), new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
            await database.InitializeAsync();
            return new(directory, database, new BackupService(database, directory, NullLogger<BackupService>.Instance));
        }
        public async Task InsertGraphAsync(string projectName)
        {
            var db = await Database.GetConnectionAsync(); const string now = "2026-08-23T00:00:00Z";
            await db.ExecuteAsync("INSERT INTO projects(id,name,created_at,updated_at) VALUES ('project',?,?,?)", projectName, now, now);
            await db.ExecuteAsync("INSERT INTO furniture_elements(id,project_id,name,created_at,updated_at) VALUES ('element','project','element',?,?)", now, now);
            await db.ExecuteAsync("INSERT INTO materials(id,name,type,thickness_mm,created_at,updated_at) VALUES ('material','material','chipboard',18,?,?)", now, now);
            await db.ExecuteAsync("INSERT INTO project_materials(project_id,material_id) VALUES ('project','material')");
            await db.ExecuteAsync("INSERT INTO parts(id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,created_at,updated_at) VALUES ('part','element','part',1,100,50,'material',?,?)", now, now);
            await db.ExecuteAsync("INSERT INTO edge_bands(id,name,type,thickness_mm,created_at,updated_at) VALUES ('edge','edge','abs',1,?,?)", now, now);
            await db.ExecuteAsync("INSERT INTO edge_band_assignments(id,part_id,side,edge_band_id,created_at,updated_at) VALUES ('assignment','part','top','edge',?,?)", now, now);
        }
        public async Task<(int Projects,int Elements,int Parts,int Materials,int ProjectMaterials,int Edges,int Assignments)> CountsAsync()
        {
            var db = await Database.GetConnectionAsync();
            return (await Count("projects"), await Count("furniture_elements"), await Count("parts"), await Count("materials"), await Count("project_materials"), await Count("edge_bands"), await Count("edge_band_assignments"));
            Task<int> Count(string table) => db.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table}");
        }
        public async ValueTask DisposeAsync()
        {
            await (await Database.GetConnectionAsync()).CloseAsync();
            try { System.IO.Directory.Delete(Directory, true); } catch { }
        }
    }
}
