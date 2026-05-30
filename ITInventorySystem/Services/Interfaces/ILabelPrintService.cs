using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface ILabelPrintService
{
    Task PrintAssetLabelAsync(Asset asset, CancellationToken cancellationToken = default);
}
