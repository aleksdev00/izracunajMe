using SQLite;

namespace FurnitureCuttingAssistant.Data.Database;

public interface IDatabaseService
{
    string DatabasePath { get; }
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default);
    Task RunInTransactionAsync(Action<SQLiteConnection> operation, CancellationToken cancellationToken = default);
    Task CreateConsistentSnapshotAsync(string destinationPath, CancellationToken cancellationToken = default);
    Task ReplaceDatabaseAsync(string validatedDatabasePath, CancellationToken cancellationToken = default);
}
