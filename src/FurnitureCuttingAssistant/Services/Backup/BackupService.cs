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
    public const int MaximumEntryCount = 8;
    public const long MaximumMetadataBytes = 64 * 1024;
    public const long MaximumDatabaseBytes = 512L * 1024 * 1024;
    public const long MaximumTotalUncompressedBytes = MaximumDatabaseBytes + MaximumMetadataBytes;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<string> CreateBackupAsync(string appVersion, DateTimeOffset? createdAt = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appVersion);
        Directory.CreateDirectory(workingDirectory);
        var timestamp = createdAt ?? DateTimeOffset.UtcNow;
        var unique = Guid.NewGuid().ToString("N");
        var snapshotPath = Path.Combine(workingDirectory, $"backup-snapshot-{unique}.db3");
        var archivePath = Path.Combine(workingDirectory, $"IzracunajMe_Backup_{timestamp:yyyy-MM-dd_HH-mm}_{unique[..6]}.zip");
        var partialPath = archivePath + ".partial";
        try
        {
            await database.CreateConsistentSnapshotAsync(snapshotPath, cancellationToken).ConfigureAwait(false);
            var migrationVersion = await ReadAndValidateDatabaseAsync(snapshotPath, cancellationToken).ConfigureAwait(false);
            var metadata = new BackupMetadata(CurrentFormatVersion, appVersion, timestamp.ToUniversalTime(), migrationVersion);
            await using var output = new FileStream(partialPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
            archive.CreateEntryFromFile(snapshotPath, DatabaseEntryName, CompressionLevel.Optimal);
            var metadataEntry = archive.CreateEntry(MetadataEntryName, CompressionLevel.Optimal);
            await using var metadataStream = metadataEntry.Open();
            await JsonSerializer.SerializeAsync(metadataStream, metadata, JsonOptions, cancellationToken).ConfigureAwait(false);
            archive.Dispose();
            await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            output.Close();
            File.Move(partialPath, archivePath, false);
            return archivePath;
        }
        catch { DeleteIfExists(partialPath); DeleteIfExists(archivePath); throw; }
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
            if (archive.Entries.Count is 0 or > MaximumEntryCount) throw new InvalidBackupException("Backup structure is invalid.");
            foreach (var entry in archive.Entries) ValidateEntryPath(entry.FullName);
            var metadataEntries = archive.Entries.Where(x => x.FullName == MetadataEntryName).ToArray();
            var databaseEntries = archive.Entries.Where(x => x.FullName == DatabaseEntryName).ToArray();
            if (metadataEntries.Length != 1 || databaseEntries.Length != 1) throw new InvalidBackupException("Backup critical entries are missing or duplicated.");
            if (archive.Entries.Any(x => x.FullName != MetadataEntryName && x.FullName != DatabaseEntryName)) throw new InvalidBackupException("Backup contains unexpected entries.");
            var metadataEntry = metadataEntries[0];
            var databaseEntry = databaseEntries[0];
            if (metadataEntry.Length is <= 0 or > MaximumMetadataBytes) throw new InvalidBackupException("Backup metadata size is invalid.");
            if (databaseEntry.Length <= 0) throw new InvalidBackupException("Backup database is empty.");
            if (databaseEntry.Length > MaximumDatabaseBytes || archive.Entries.Sum(x => x.Length) > MaximumTotalUncompressedBytes)
                throw new InvalidBackupException("Backup is too large.");
            BackupMetadata? metadata;
            await using (var stream = metadataEntry.Open())
                metadata = await JsonSerializer.DeserializeAsync<BackupMetadata>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
            if (metadata is null || metadata.BackupFormatVersion != CurrentFormatVersion)
                throw new InvalidBackupException("Backup format is unsupported.");
            if (metadata.DatabaseMigrationVersion > DatabaseConstants.CurrentMigrationVersion)
                throw new InvalidBackupException("Backup database is newer than this application.");
            await using (var source = databaseEntry.Open())
            await using (var destination = new FileStream(extractedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await CopyBoundedAsync(source, destination, MaximumDatabaseBytes, cancellationToken).ConfigureAwait(false);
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
            var foreignKeyViolations = await connection.QueryAsync<ForeignKeyViolation>("PRAGMA foreign_key_check").ConfigureAwait(false);
            if (foreignKeyViolations.Count != 0) throw new InvalidBackupException("Database contains invalid relationships.");
            return version;
        }
        finally { await connection.CloseAsync().ConfigureAwait(false); }
    }


    private static void ValidateEntryPath(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Contains('\\') || name.StartsWith('/') || Path.IsPathRooted(name) ||
            name.Split('/').Any(segment => segment is ".." or "." or ""))
            throw new InvalidBackupException("Backup contains an unsafe path.");
    }

    private static async Task CopyBoundedAsync(Stream source, Stream destination, long maximumBytes, CancellationToken cancellationToken)
    {
        var buffer = new byte[81920]; long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            total = checked(total + read);
            if (total > maximumBytes) throw new InvalidBackupException("Backup database is too large.");
            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }
    }

    private static void DeleteIfExists(string path) { try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } }

    private sealed class ForeignKeyViolation
    {
        [Column("table")] public string Table { get; set; } = string.Empty;
        [Column("rowid")] public long RowId { get; set; }
    }
}
