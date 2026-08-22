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
            connection ??= new SQLiteAsyncConnection(DatabasePath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);
            await connection.ExecuteAsync("PRAGMA foreign_keys = ON").ConfigureAwait(false);
            await connection.ExecuteScalarAsync<int>($"PRAGMA busy_timeout = {DatabaseConstants.BusyTimeoutMilliseconds}").ConfigureAwait(false);
            try
            {
                await connection.ExecuteScalarAsync<string>("PRAGMA journal_mode = WAL").ConfigureAwait(false);
            }
            catch (SQLiteException exception)
            {
                logger.LogWarning(exception, "WAL mode could not be enabled; SQLite will use its available journal mode.");
            }

            await migrationRunner.RunAsync(connection, cancellationToken).ConfigureAwait(false);
            initialized = true;
            logger.LogInformation("Database initialized at {DatabasePath}.", DatabasePath);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Database initialization failed at {DatabasePath}; the database was preserved.", DatabasePath);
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
}
