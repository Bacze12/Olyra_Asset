using ITInventorySystem.Models;
using ITInventorySystem.Repositories.Interfaces;

namespace ITInventorySystem.Services.Interfaces;

public interface IAssetService
{
    Task<IEnumerable<Asset>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Asset?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Asset> AddAsync(Asset asset, CancellationToken cancellationToken = default);
    Task<Asset> UpdateAsync(Asset asset, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> SearchAsync(string query, int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetByCategoryAsync(AssetCategory category, int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetByStatusAsync(AssetStatus status, int companyId, CancellationToken cancellationToken = default);
    Task<AssetDashboardStats> GetDashboardStatsAsync(int companyId, CancellationToken cancellationToken = default);
}
