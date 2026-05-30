using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Repositories;

public class SiteRepository : ISiteRepository
{
    private readonly AppDbContext _context;

    public SiteRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Site>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Sites
            .AsNoTracking()
            .Include(s => s.Company)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Site?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Sites
            .AsNoTracking()
            .Include(s => s.Company)
            .Include(s => s.Assets)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Site> AddAsync(Site entity, CancellationToken cancellationToken = default)
    {
        _context.Sites.Add(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task<Site> UpdateAsync(Site entity, CancellationToken cancellationToken = default)
    {
        _context.Sites.Update(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity;
    }

    public async Task DeleteAsync(Site entity, CancellationToken cancellationToken = default)
    {
        _context.Sites.Remove(entity);
        await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<Site>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Sites
            .AsNoTracking()
            .Where(s => s.CompanyId == companyId && s.IsActive)
            .Include(s => s.Company)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Site?> GetByNameAsync(string name, int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Sites
            .AsNoTracking()
            .Include(s => s.Company)
            .FirstOrDefaultAsync(
                s => s.CompanyId == companyId && s.Name == name,
                cancellationToken)
            .ConfigureAwait(false);
    }
}
