namespace FurnitureCuttingAssistant.Services.Backup;

public interface IBackupService
{
    Task<string> CreateBackupAsync(string appVersion, DateTimeOffset? createdAt = null, CancellationToken cancellationToken = default);
    Task<BackupValidationResult> ValidateAsync(string backupPath, CancellationToken cancellationToken = default);
    Task RestoreAsync(string backupPath, CancellationToken cancellationToken = default);
}
