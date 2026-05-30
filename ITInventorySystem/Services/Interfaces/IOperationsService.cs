using ITInventorySystem.Models;

namespace ITInventorySystem.Services.Interfaces;

public interface IOperationsService
{
    Task<IEnumerable<AssetCategoryRule>> GetCategoryRulesAsync(int companyId, CancellationToken cancellationToken = default);
    Task<AssetCategoryRule> SaveCategoryRuleAsync(AssetCategoryRule rule, CancellationToken cancellationToken = default);
    Task<IEnumerable<SoftwareLicense>> GetSoftwareLicensesAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<AccessAccount>> GetAccessAccountsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<SoftwareLicense> AddSoftwareLicenseAsync(SoftwareLicense license, CancellationToken cancellationToken = default);
    Task<SoftwareLicense> UpdateSoftwareLicenseAsync(SoftwareLicense license, CancellationToken cancellationToken = default);
    Task<IEnumerable<SoftwareLicenseAssignment>> GetSoftwareLicenseAssignmentsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<SoftwareLicenseAssignment> AssignSoftwareLicenseAsync(SoftwareLicenseAssignment assignment, CancellationToken cancellationToken = default);
    Task ReleaseSoftwareLicenseAssignmentAsync(int assignmentId, string? reason = null, CancellationToken cancellationToken = default);
    Task<SoftwareLicenseAssignment> ReassignSoftwareLicenseAsync(int sourceAssignmentId, SoftwareLicenseAssignment assignment, CancellationToken cancellationToken = default);
    Task<IEnumerable<Employee>> GetCompanyEmployeesAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Asset>> GetCompanyAssetsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<MaintenanceRecord>> GetRecentMaintenanceRecordsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<MaintenanceRecord> AddMaintenanceRecordAsync(MaintenanceRecord record, CancellationToken cancellationToken = default);
    Task<IEnumerable<AssetAssignment>> GetRecentAssignmentsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<AssetAssignment>> GetAssetAssignmentsAsync(int assetId, CancellationToken cancellationToken = default);
    Task RecordAssignmentAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);
    Task RecordTemporaryLoanAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);
    Task ReturnAssetAssignmentAsync(int assignmentId, string? notes = null, CancellationToken cancellationToken = default);
    Task RetireAssetAsync(int assetId, string reason, CancellationToken cancellationToken = default);
    Task<IEnumerable<AssetDocument>> GetRecentDocumentsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<AssetDocument>> GetAssetDocumentsAsync(int assetId, CancellationToken cancellationToken = default);
    Task<AssetDocument> AddAssetDocumentAsync(AssetDocument document, CancellationToken cancellationToken = default);
    Task<IEnumerable<ContractRenewal>> GetContractRenewalsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<ContractRenewal> AddContractRenewalAsync(ContractRenewal renewal, CancellationToken cancellationToken = default);
    Task<IEnumerable<AssetFinancialInsight>> GetAssetFinancialInsightsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<IEnumerable<EmployeeOffboarding>> GetEmployeeOffboardingsAsync(int companyId, CancellationToken cancellationToken = default);
    Task<EmployeeOffboarding> RegisterEmployeeOffboardingAsync(EmployeeOffboarding checklist, CancellationToken cancellationToken = default);
    Task<IEnumerable<AuditLogEntry>> GetRecentAuditEntriesAsync(int companyId, CancellationToken cancellationToken = default);
}
