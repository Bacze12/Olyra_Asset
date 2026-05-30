using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface ISyncBridgeService
{
    Task<string> ExportBundleAsync(CancellationToken cancellationToken = default);
    Task<SyncImportResult> ImportBundleAsync(string filePath, CancellationToken cancellationToken = default);
}
