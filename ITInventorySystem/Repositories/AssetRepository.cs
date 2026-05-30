using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Repositories;

public class AssetRepository : IAssetRepository
{
    private readonly AppDbContext _context;

    public AssetRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Asset>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Assets
            .AsNoTracking()
            .Include(a => a.Company)
            .Include(a => a.Site)
            .Include(a => a.Department)
            .Include(a => a.AssignedEmployee)
            .Include(a => a.Documents)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Asset?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Assets
            .AsNoTracking()
            .Include(a => a.Company)
            .Include(a => a.Site)
            .Include(a => a.Department)
            .Include(a => a.AssignedEmployee)
            .Include(a => a.MaintenanceRecords)
            .Include(a => a.AssignmentHistory)
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Asset> AddAsync(Asset entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        _context.Assets.Add(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<Asset> UpdateAsync(Asset entity, CancellationToken cancellationToken = default)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _context.Assets.Update(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task DeleteAsync(Asset entity, CancellationToken cancellationToken = default)
    {
        _context.Assets.Remove(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> SearchAsync(string query, int companyId, CancellationToken cancellationToken = default)
    {
        var lowerQuery = query.ToLower();
        return await _context.Assets
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId &&
                   (a.InternalCode.ToLower().Contains(lowerQuery) ||
                    a.Name.ToLower().Contains(lowerQuery) ||
                    (a.Brand != null && a.Brand.ToLower().Contains(lowerQuery)) ||
                    (a.Model != null && a.Model.ToLower().Contains(lowerQuery)) ||
                    (a.SerialNumber != null && a.SerialNumber.ToLower().Contains(lowerQuery))))
            .Include(a => a.Company)
            .Include(a => a.Site)
            .Include(a => a.Department)
            .Include(a => a.AssignedEmployee)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Assets
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId)
            .Include(a => a.Company)
            .Include(a => a.Site)
            .Include(a => a.Department)
            .Include(a => a.AssignedEmployee)
            .Include(a => a.Documents)
            .OrderBy(a => a.InternalCode)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> GetByCategoryAsync(AssetCategory category, int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Assets
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.Category == category)
            .Include(a => a.Company)
            .Include(a => a.Site)
            .Include(a => a.Department)
            .Include(a => a.AssignedEmployee)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> GetByStatusAsync(AssetStatus status, int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Assets
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.Status == status)
            .Include(a => a.Company)
            .Include(a => a.Site)
            .Include(a => a.Department)
            .Include(a => a.AssignedEmployee)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<AssetDashboardStats> GetDashboardStatsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var assets = await _context.Assets
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId)
            .Include(a => a.Site)
            .Include(a => a.Department)
            .Include(a => a.Documents)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var today = DateTime.UtcNow.Date;
        var expiringLimit = today.AddDays(45);
        var licenses = await _context.SoftwareLicenses
            .AsNoTracking()
            .Where(l => l.CompanyId == companyId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var stats = new AssetDashboardStats
        {
            TotalAssets = assets.Count,
            ActiveAssets = assets.Count(a => a.Status == AssetStatus.Active),
            AvailableAssets = assets.Count(a =>
                a.Status == AssetStatus.Active &&
                !a.AssignedEmployeeId.HasValue &&
                !a.DepartmentId.HasValue),
            DamagedAssets = assets.Count(a => a.Status == AssetStatus.Damaged),
            UnderMaintenanceAssets = assets.Count(a => a.Status == AssetStatus.UnderMaintenance),
            RetiredAssets = assets.Count(a => a.Status == AssetStatus.Retired),
            WarrantyExpiringSoon = assets.Count(a => a.WarrantyExpiration.HasValue && a.WarrantyExpiration.Value.Date <= expiringLimit),
            LicensesExpiringSoon = licenses.Count(l => l.RenewalDate.HasValue && l.RenewalDate.Value.Date <= expiringLimit),
            AssignedAssets = assets.Count(a => a.AssignedEmployeeId.HasValue),
            AttachedDocuments = assets.Sum(a => a.Documents.Count),
            TotalLicenseCost = licenses.Sum(l => l.GetProjectedAnnualCost()),
            AssetsByCategory = assets
                .GroupBy(a => a.Category)
                .ToDictionary(g => g.Key, g => g.Count()),
            AssetsByDepartment = assets
                .Where(a => a.Department != null)
                .GroupBy(a => a.Department!.Name)
                .ToDictionary(g => g.Key, g => g.Count()),
            AssetsBySite = assets
                .GroupBy(a => a.Site != null ? a.Site.Name : "Sin sede")
                .ToDictionary(g => g.Key, g => g.Count())
        };

        return stats;
    }
}
