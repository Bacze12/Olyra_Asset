using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface IBudgetService
{
    Task<IEnumerable<BudgetRequest>> GetBudgetRequestsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<BudgetRequest?> GetBudgetRequestAsync(int id, CancellationToken cancellationToken = default);
    Task<BudgetRequest> SaveBudgetRequestAsync(BudgetRequest request, CancellationToken cancellationToken = default);
    Task DeleteBudgetRequestAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Vendor>> GetVendorsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<Vendor> SaveVendorAsync(Vendor vendor, CancellationToken cancellationToken = default);
    Task<IEnumerable<CostCenterAccount>> GetCostCentersAsync(int companyId, CancellationToken cancellationToken = default);
    Task<CostCenterAccount> SaveCostCenterAsync(CostCenterAccount account, CancellationToken cancellationToken = default);
    Task ExportBudgetRequestHtmlAsync(int budgetRequestId, string outputPath, CancellationToken cancellationToken = default);
    Task ExportBudgetRequestPdfAsync(int budgetRequestId, string outputPath, CancellationToken cancellationToken = default);
    Task PrintBudgetRequestAsync(int budgetRequestId, CancellationToken cancellationToken = default);
}
