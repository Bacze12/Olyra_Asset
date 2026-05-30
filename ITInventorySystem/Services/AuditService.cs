using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class AuditService : IAuditService
{
    private readonly AppDbContext _context;

    public AuditService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLogEntry> RecordAsync(
        int companyId,
        string entityType,
        string action,
        string summary,
        int? entityId = null,
        string? detail = null,
        string severity = "Info",
        string area = "TI",
        string actor = "Sistema",
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditLogEntry
        {
            CompanyId = companyId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            Summary = summary,
            Detail = detail,
            Severity = severity,
            Area = area,
            Actor = actor,
            OccurredAt = DateTime.UtcNow
        };

        _context.AuditLogEntries.Add(entry);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entry;
    }

    public async Task<IEnumerable<AuditLogEntry>> GetRecentByCompanyAsync(int companyId, int take = 20, CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogEntries
            .AsNoTracking()
            .Where(e => e.CompanyId == companyId)
            .OrderByDescending(e => e.OccurredAt)
            .Take(take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<AuditLogEntry>> GetRecentCorporateAsync(int take = 40, CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogEntries
            .AsNoTracking()
            .Include(e => e.Company)
            .OrderByDescending(e => e.OccurredAt)
            .Take(take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
