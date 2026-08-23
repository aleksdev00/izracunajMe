using System.IO.Compression;
using System.Text.Json;
using FurnitureCuttingAssistant.Data.Database;
using Microsoft.Extensions.Logging;
using SQLite;

namespace FurnitureCuttingAssistant.Services.Backup;

public sealed class BackupService(IDatabaseService database, string workingDirectory, ILogger<BackupService> logger) : IBackupService
{
    public const int CurrentFormatVersion = 1;
    public const string MetadataEntryName = "metadata.json";
    public const string DatabaseEntryName = "database/furniture_cutting.db3";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<string> CreateBackupAsync(string appVersion, DateTimeOffset? createdAt = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appVersion);
        Directory.CreateDirectory(workingDirectory);
        var timestamp = createdAt ?? DateTimeOffset.UtcNow;
        var unique = Guid.NewGuid().ToString("N");
        var snapshotPath = Path.Combine(workingDirectory, $"backup-snapshot-{unique}.db3");
        var archivePath = Path.Combine(workingDirectory, $"IzracunajMe_Backup_{timestamp:yyyy-MM-dd_HH-mm}_{unique[..6]}.zip");
        try
        {
            await database.CreateConsistentSnapshotAsync(snapshotPath, cancellationToken).ConfigureAwait(false);
            var migrationVersion = await ReadAndValidateDatabaseAsync(snapshotPath, cancellationToken).ConfigureAwait(false);
            var metadata = new BackupMetadata(CurrentFormatVersion, appVersion, timestamp.ToUniversalTime(), migrationVersion);
            await using var output = new FileStream(archivePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: false);
            archive.CreateEntryFromFile(snapshotPath, DatabaseEntryName, CompressionLevel.Optimal);
            var metadataEntry = archive.CreateEntry(MetadataEntryName, CompressionLevel.Optimal);
            await using var metadataStream = metadataEntry.Open();
            await JsonSerializer.SerializeAsync(metadataStream, metadata, JsonOptions, cancellationToken).ConfigureAwait(false);
            return archivePath;
        }
        catch { if (File.Exists(archivePath)) File.Delete(archivePath); throw; }
        finally { if (File.Exists(snapshotPath)) File.Delete(snapshotPath); }
    }

    public async Task<BackupValidationResult> ValidateAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath);
        if (!File.Exists(backupPath)) throw new InvalidBackupException("Backup file does not exist.");
        Directory.CreateDirectory(workingDirectory);
        var extractedPath = Path.Combine(workingDirectory, $"restore-validated-{Guid.NewGuid():N}.db3");
        try
        {
            using var archive = ZipFile.OpenRead(backupPath);
            var metadataEntry = archive.GetEntry(MetadataEntryName) ?? throw new InvalidBackupException("Backup metadata is missing.");
            var databaseEntry = archive.GetEntry(DatabaseEntryName) ?? throw new InvalidBackupException("Backup database is missing.");
            if (databaseEntry.Length <= 0) throw new InvalidBackupException("Backup database is empty.");
            BackupMetadata? metadata;
            await using (var stream = metadataEntry.Open())
                metadata = await JsonSerializer.DeserializeAsync<BackupMetadata>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
            if (metadata is null || metadata.BackupFormatVersion != CurrentFormatVersion)
                throw new InvalidBackupException("Backup format is unsupported.");
            if (metadata.DatabaseMigrationVersion > DatabaseConstants.CurrentMigrationVersion)
                throw new InvalidBackupException("Backup database is newer than this application.");
            await using (var source = databaseEntry.Open())
            await using (var destination = new FileStream(extractedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
            var actualMigrationVersion = await ReadAndValidateDatabaseAsync(extractedPath, cancellationToken).ConfigureAwait(false);
            if (actualMigrationVersion != metadata.DatabaseMigrationVersion)
                throw new InvalidBackupException("Backup metadata does not match its database.");
            return new BackupValidationResult(extractedPath, metadata);
        }
        catch (InvalidBackupException) { if (File.Exists(extractedPath)) File.Delete(extractedPath); throw; }
        catch (Exception exception) when (exception is InvalidDataException or JsonException or SQLiteException or IOException or UnauthorizedAccessException)
        {
            if (File.Exists(extractedPath)) File.Delete(extractedPath);
            logger.LogWarning(exception, "Backup validation failed.");
            throw new InvalidBackupException("Backup is invalid or unsupported.", exception);
        }
    }

    public async Task RestoreAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        var validated = await ValidateAsync(backupPath, cancellationToken).ConfigureAwait(false);
        try { await database.ReplaceDatabaseAsync(validated.ExtractedDatabasePath, cancellationToken).ConfigureAwait(false); }
        finally { if (File.Exists(validated.ExtractedDatabasePath)) File.Delete(validated.ExtractedDatabasePath); }
    }

    private static async Task<int> ReadAndValidateDatabaseAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = new SQLiteAsyncConnection(path, SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.FullMutex);
        try
        {
            var integrity = await connection.ExecuteScalarAsync<string>("PRAGMA integrity_check").ConfigureAwait(false);
            if (!string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase)) throw new InvalidBackupException("Database integrity check failed.");
            var required = new[] { "schema_migrations", "projects", "furniture_elements", "materials", "project_materials", "parts", "edge_bands", "edge_band_assignments", "app_settings" };
            foreach (var table in required)
                if (await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=?", table).ConfigureAwait(false) != 1)
                    throw new InvalidBackupException($"Required database table is missing: {table}.");
            var version = await connection.ExecuteScalarAsync<int>("SELECT COALESCE(MAX(version), 0) FROM schema_migrations").ConfigureAwait(false);
            if (version <= 0 || version > DatabaseConstants.CurrentMigrationVersion) throw new InvalidBackupException("Database migration version is unsupported.");
            await connection.ExecuteScalarAsync<int>("PRAGMA foreign_key_check").ConfigureAwait(false);
            return version;
        }
        finally { await connection.CloseAsync().ConfigureAwait(false); }
    }
}
