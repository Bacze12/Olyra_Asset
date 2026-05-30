using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface IExportService
{
    Task ExportToCsvAsync(IEnumerable<Asset> assets, string filePath, CancellationToken cancellationToken = default);
    Task ExportToJsonAsync(IEnumerable<Asset> assets, string filePath, CancellationToken cancellationToken = default);
    Task ExportToExcelAsync(IEnumerable<Asset> assets, string filePath, CancellationToken cancellationToken = default);
    Task BackupDatabaseAsync(string destinationPath, CancellationToken cancellationToken = default);
    Task RestoreDatabaseAsync(string sourcePath, CancellationToken cancellationToken = default);
}
