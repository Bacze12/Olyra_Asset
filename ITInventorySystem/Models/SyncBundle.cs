namespace ITInventorySystem.Models;

public class SyncBundle
{
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
    public string Device { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public List<Company> Companies { get; set; } = [];
    public List<Department> Departments { get; set; } = [];
    public List<Employee> Employees { get; set; } = [];
    public List<Asset> Assets { get; set; } = [];
    public List<AssetCategoryRule> CategoryRules { get; set; } = [];
    public List<AccessAccount> AccessAccounts { get; set; } = [];
    public List<SoftwareLicense> Licenses { get; set; } = [];
    public List<SoftwareLicenseAssignment> LicenseAssignments { get; set; } = [];
    public List<CostCenterAccount> CostCenters { get; set; } = [];
    public List<Vendor> Vendors { get; set; } = [];
    public List<BudgetRequest> BudgetRequests { get; set; } = [];
    public List<BudgetRequestItem> BudgetRequestItems { get; set; } = [];
    public List<AssetAssignment> Assignments { get; set; } = [];
    public List<MaintenanceRecord> MaintenanceRecords { get; set; } = [];
    public List<AssetDocument> Documents { get; set; } = [];
    public List<ContractRenewal> ContractRenewals { get; set; } = [];
    public List<EmployeeOffboarding> EmployeeOffboardings { get; set; } = [];
    public List<AuditLogEntry> AuditEntries { get; set; } = [];
}

public class SyncImportResult
{
    public int CompaniesProcessed { get; set; }
    public int AssetsProcessed { get; set; }
    public int LicensesProcessed { get; set; }
    public int AccessAccountsProcessed { get; set; }
    public int AssignmentsProcessed { get; set; }
    public int MaintenanceProcessed { get; set; }
    public int DocumentsProcessed { get; set; }
    public int BudgetsProcessed { get; set; }
    public int RenewalsProcessed { get; set; }
    public int OffboardingsProcessed { get; set; }

    public override string ToString()
    {
        return $"Empresas: {CompaniesProcessed}, activos: {AssetsProcessed}, licencias: {LicensesProcessed}, cuentas/accesos: {AccessAccountsProcessed}, asignaciones: {AssignmentsProcessed}, mantenciones: {MaintenanceProcessed}, documentos: {DocumentsProcessed}, renovaciones: {RenewalsProcessed}, offboarding: {OffboardingsProcessed}, presupuestos: {BudgetsProcessed}";
    }
}
