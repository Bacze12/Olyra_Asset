using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Repositories;

public class MaintenanceRepository : IMaintenanceRepository
{
    private readonly AppDbContext _context;

    public MaintenanceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<MaintenanceRecord>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.MaintenanceRecords
            .AsNoTracking()
            .Include(m => m.Asset)
            .OrderByDescending(m => m.PerformedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<MaintenanceRecord?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.MaintenanceRecords
            .AsNoTracking()
            .Include(m => m.Asset)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<MaintenanceRecord> AddAsync(MaintenanceRecord entity, CancellationToken cancellationToken = default)
    {
        entity.PerformedAt = DateTime.UtcNow;
        _context.MaintenanceRecords.Add(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<MaintenanceRecord> UpdateAsync(MaintenanceRecord entity, CancellationToken cancellationToken = default)
    {
        _context.MaintenanceRecords.Update(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task DeleteAsync(MaintenanceRecord entity, CancellationToken cancellationToken = default)
    {
        _context.MaintenanceRecords.Remove(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<MaintenanceRecord>> GetByAssetAsync(int assetId, CancellationToken cancellationToken = default)
    {
        return await _context.MaintenanceRecords
            .AsNoTracking()
            .Where(m => m.AssetId == assetId)
            .Include(m => m.Asset)
            .OrderByDescending(m => m.PerformedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<MaintenanceRecord>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.MaintenanceRecords
            .AsNoTracking()
            .Where(m => m.Asset.CompanyId == companyId)
            .Include(m => m.Asset)
            .OrderByDescending(m => m.PerformedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
