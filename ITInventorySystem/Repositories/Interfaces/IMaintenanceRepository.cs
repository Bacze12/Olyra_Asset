using ITInventorySystem.Models;

namespace ITInventorySystem.Repositories.Interfaces;

public interface IMaintenanceRepository : IRepository<MaintenanceRecord>
{
    Task<IEnumerable<MaintenanceRecord>> GetByAssetAsync(int assetId, CancellationToken cancellationToken = default);
    Task<IEnumerable<MaintenanceRecord>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
}
