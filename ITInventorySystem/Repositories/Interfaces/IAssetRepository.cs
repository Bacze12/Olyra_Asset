using ITInventorySystem.Models;

namespace ITInventorySystem.Repositories.Interfaces;

public interface IAssetRepository : IRepository<Asset>
{
    Task<IEnumerable<Asset>> SearchAsync(string query, int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetByCategoryAsync(AssetCategory category, int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetByStatusAsync(AssetStatus status, int companyId, CancellationToken cancellationToken = default);
    Task<AssetDashboardStats> GetDashboardStatsAsync(int companyId, CancellationToken cancellationToken = default);
}

public class AssetDashboardStats
{
    public int TotalAssets { get; set; }
    public int ActiveAssets { get; set; }
    public int AvailableAssets { get; set; }
    public int DamagedAssets { get; set; }
    public int UnderMaintenanceAssets { get; set; }
    public int RetiredAssets { get; set; }
    public int WarrantyExpiringSoon { get; set; }
    public int LicensesExpiringSoon { get; set; }
    public int AssignedAssets { get; set; }
    public int AttachedDocuments { get; set; }
    public decimal TotalLicenseCost { get; set; }
    public Dictionary<AssetCategory, int> AssetsByCategory { get; set; } = [];
    public Dictionary<string, int> AssetsByDepartment { get; set; } = [];
    public Dictionary<string, int> AssetsBySite { get; set; } = [];
}
