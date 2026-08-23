using System.Text.Json.Serialization;

namespace FurnitureCuttingAssistant.Services.Backup;

public sealed record BackupMetadata(
    [property: JsonPropertyName("backupFormatVersion")] int BackupFormatVersion,
    [property: JsonPropertyName("appVersion")] string AppVersion,
    [property: JsonPropertyName("createdAtUtc")] DateTimeOffset CreatedAtUtc,
    [property: JsonPropertyName("databaseMigrationVersion")] int DatabaseMigrationVersion);

public sealed record BackupValidationResult(string ExtractedDatabasePath, BackupMetadata Metadata);

public sealed class InvalidBackupException : Exception
{
    public InvalidBackupException(string message) : base(message) { }
    public InvalidBackupException(string message, Exception innerException) : base(message, innerException) { }
}
