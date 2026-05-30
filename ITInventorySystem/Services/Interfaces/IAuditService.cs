using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface IAuditService
{
    Task<AuditLogEntry> RecordAsync(
        int companyId,
        string entityType,
        string action,
        string summary,
        int? entityId = null,
        string? detail = null,
        string severity = "Info",
        string area = "TI",
        string actor = "Sistema",
        CancellationToken cancellationToken = default);

    Task<IEnumerable<AuditLogEntry>> GetRecentByCompanyAsync(int companyId, int take = 20, CancellationToken cancellationToken = default);
    Task<IEnumerable<AuditLogEntry>> GetRecentCorporateAsync(int take = 40, CancellationToken cancellationToken = default);
}
