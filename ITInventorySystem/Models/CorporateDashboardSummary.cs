namespace ITInventorySystem.Models;

public class CorporateDashboardSummary
{
    public int TotalCompanies { get; set; }
    public int ActiveCompanies { get; set; }
    public int TotalAssets { get; set; }
    public int AssetsWithoutResponsible { get; set; }
    public int AssetsWithoutCostCenter { get; set; }
    public int AssetsWithoutDepartment { get; set; }
    public int WarrantiesExpiringSoon { get; set; }
    public int LicensesExpiringSoon { get; set; }
    public decimal TotalAnnualLicenseCost { get; set; }
    public decimal TotalApprovedSpend { get; set; }
    public decimal TotalBudgetCapacity { get; set; }
    public double ControlCoveragePercentage { get; set; }
    public int CriticalAlertsCount { get; set; }
    public int OpenBudgetRequests { get; set; }
    public int AssetsWithoutDocuments { get; set; }
    public int LicenseAssignmentsCount { get; set; }
    public double ExecutiveReadinessScore { get; set; }
    public string ExecutiveStatus { get; set; } = "Operativo";
    public List<CorporateCompanyHealthSnapshot> Companies { get; set; } = [];
    public List<CorporateCostCenterSummary> CostCenters { get; set; } = [];
    public List<CorporateAlert> Alerts { get; set; } = [];
    public List<AuditLogEntry> RecentAuditEntries { get; set; } = [];
}

public class CorporateCompanyHealthSnapshot
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string CompanyCode { get; set; } = string.Empty;
    public int TotalAssets { get; set; }
    public int ExpiringLicenses { get; set; }
    public int ExpiringWarranties { get; set; }
    public int AssetsWithoutResponsible { get; set; }
    public int AssetsWithoutCostCenter { get; set; }
    public int AssetsWithoutDepartment { get; set; }
    public int AssetsWithoutDocuments { get; set; }
    public int LicenseAssignmentsCount { get; set; }
    public decimal AnnualLicenseCost { get; set; }
    public decimal ApprovedSpend { get; set; }
    public decimal BudgetCapacity { get; set; }
    public double BudgetUsagePercentage { get; set; }
    public double ControlCoveragePercentage { get; set; }
}

public class CorporateCostCenterSummary
{
    public string CompanyCode { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal AnnualBudget { get; set; }
    public decimal ApprovedSpend { get; set; }
    public double UsagePercentage { get; set; }
}

public class CorporateAlert
{
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Severity { get; set; } = "Media";
    public string Color { get; set; } = "#FFF39C12";
}
