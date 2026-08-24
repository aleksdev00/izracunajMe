using SQLite;

namespace FurnitureCuttingAssistant.Data.Database;

public interface IDatabaseService
{
    string DatabasePath { get; }
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default);
    Task RunInTransactionAsync(Action<SQLiteConnection> operation, CancellationToken cancellationToken = default);
    async Task<string> QuickCheckAsync(CancellationToken cancellationToken = default)
    {
        var connection = await GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        return await connection.ExecuteScalarAsync<string>("PRAGMA quick_check").ConfigureAwait(false);
    }
    Task CreateConsistentSnapshotAsync(string destinationPath, CancellationToken cancellationToken = default);
    Task ReplaceDatabaseAsync(string validatedDatabasePath, CancellationToken cancellationToken = default);
}
