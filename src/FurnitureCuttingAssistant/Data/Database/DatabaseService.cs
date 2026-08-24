using FurnitureCuttingAssistant.Data.Migrations;
using Microsoft.Extensions.Logging;
using SQLite;

namespace FurnitureCuttingAssistant.Data.Database;

public sealed class DatabaseService : IDatabaseService
{
    private readonly MigrationRunner migrationRunner;
    private readonly ILogger<DatabaseService> logger;
    private readonly SemaphoreSlim initializationLock = new(1, 1);
    private SQLiteAsyncConnection? connection;
    private bool initialized;

    public DatabaseService(string databasePath, MigrationRunner migrationRunner, ILogger<DatabaseService> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        DatabasePath = databasePath;
        this.migrationRunner = migrationRunner;
        this.logger = logger;
    }

    public string DatabasePath { get; }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (initialized) return;
        await initializationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (initialized) return;
            connection ??= CreateConnection();
            await ConfigureAndMigrateAsync(connection, cancellationToken).ConfigureAwait(false);
            initialized = true;
            logger.LogInformation("Database initialized at {DatabasePath}.", DatabasePath);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Database initialization failed at {DatabasePath}; the database was preserved.", DatabasePath);
            if (connection is not null) await connection.CloseAsync().ConfigureAwait(false);
            connection = null;
            initialized = false;
            throw;
        }
        finally { initializationLock.Release(); }
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken).ConfigureAwait(false);
        return connection!;
    }

    public async Task RunInTransactionAsync(Action<SQLiteConnection> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var database = await GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        await database.RunInTransactionAsync(operation).ConfigureAwait(false);
    }

    public async Task<string> QuickCheckAsync(CancellationToken cancellationToken = default)
    {
        var database = await GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return await database.ExecuteScalarAsync<string>("PRAGMA quick_check").ConfigureAwait(false);
    }

    public async Task CreateConsistentSnapshotAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        var database = await GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var fullPath = Path.GetFullPath(destinationPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        if (File.Exists(fullPath)) File.Delete(fullPath);
        cancellationToken.ThrowIfCancellationRequested();

        // VACUUM INTO creates a transactionally consistent, compact database and includes committed WAL data.
        var escapedPath = fullPath.Replace("'", "''", StringComparison.Ordinal);
        await database.ExecuteAsync($"VACUUM INTO '{escapedPath}'").ConfigureAwait(false);
    }

    public async Task ReplaceDatabaseAsync(string validatedDatabasePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(validatedDatabasePath);
        if (!File.Exists(validatedDatabasePath)) throw new FileNotFoundException("Validated replacement database was not found.", validatedDatabasePath);

        await initializationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        var previousPath = DatabasePath + ".restore-previous";
        try
        {
            if (connection is not null) await connection.CloseAsync().ConfigureAwait(false);
            connection = null;
            initialized = false;
            DeleteSidecars(DatabasePath);
            if (File.Exists(previousPath)) File.Delete(previousPath);
            if (File.Exists(DatabasePath)) File.Move(DatabasePath, previousPath);

            try
            {
                File.Copy(validatedDatabasePath, DatabasePath, overwrite: false);
                connection = CreateConnection();
                await ConfigureAndMigrateAsync(connection, cancellationToken).ConfigureAwait(false);
                initialized = true;
                if (File.Exists(previousPath)) File.Delete(previousPath);
            }
            catch
            {
                if (connection is not null) await connection.CloseAsync().ConfigureAwait(false);
                connection = null;
                DeleteSidecars(DatabasePath);
                if (File.Exists(DatabasePath)) File.Delete(DatabasePath);
                if (File.Exists(previousPath)) File.Move(previousPath, DatabasePath);
                connection = CreateConnection();
                await ConfigureAndMigrateAsync(connection, CancellationToken.None).ConfigureAwait(false);
                initialized = true;
                throw;
            }
        }
        finally { initializationLock.Release(); }
    }

    private SQLiteAsyncConnection CreateConnection() => new(DatabasePath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);

    private async Task ConfigureAndMigrateAsync(SQLiteAsyncConnection database, CancellationToken cancellationToken)
    {
        await database.ExecuteAsync("PRAGMA foreign_keys = ON").ConfigureAwait(false);
        await database.ExecuteScalarAsync<int>($"PRAGMA busy_timeout = {DatabaseConstants.BusyTimeoutMilliseconds}").ConfigureAwait(false);
        try { await database.ExecuteScalarAsync<string>("PRAGMA journal_mode = WAL").ConfigureAwait(false); }
        catch (SQLiteException exception) { logger.LogWarning(exception, "WAL mode could not be enabled; SQLite will use its available journal mode."); }
        await migrationRunner.RunAsync(database, cancellationToken).ConfigureAwait(false);
        var foreignKeysEnabled = await database.ExecuteScalarAsync<int>("PRAGMA foreign_keys").ConfigureAwait(false);
        if (foreignKeysEnabled != 1) throw new InvalidOperationException("SQLite foreign-key enforcement could not be enabled.");
    }

    private static void DeleteSidecars(string path)
    {
        foreach (var suffix in new[] { "-wal", "-shm" })
            if (File.Exists(path + suffix)) File.Delete(path + suffix);
    }
}
