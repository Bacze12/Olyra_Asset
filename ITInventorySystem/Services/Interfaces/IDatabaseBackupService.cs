namespace ITInventorySystem.Services.Interfaces;

public interface IDatabaseBackupService
{
    string GetDefaultBackupFileName();
    Task ExportBackupAsync(string destinationPath, CancellationToken cancellationToken = default);
    Task RestoreBackupAsync(string sourcePath, CancellationToken cancellationToken = default);
}
