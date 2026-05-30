using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface ICorporateDashboardService
{
    Task<CorporateDashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
}
