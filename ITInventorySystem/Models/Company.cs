namespace ITInventorySystem.Models;

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    public ICollection<Site> Sites { get; set; } = new List<Site>();
    public ICollection<Department> Departments { get; set; } = new List<Department>();
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<AssetCategoryRule> CategoryRules { get; set; } = new List<AssetCategoryRule>();
    public ICollection<SoftwareLicense> SoftwareLicenses { get; set; } = new List<SoftwareLicense>();
    public ICollection<AssetAssignment> AssetAssignments { get; set; } = new List<AssetAssignment>();
    public ICollection<AssetDocument> AssetDocuments { get; set; } = new List<AssetDocument>();
    public ICollection<SoftwareLicenseAssignment> SoftwareLicenseAssignments { get; set; } = new List<SoftwareLicenseAssignment>();
    public ICollection<AccessAccount> AccessAccounts { get; set; } = new List<AccessAccount>();
    public ICollection<ContractRenewal> ContractRenewals { get; set; } = new List<ContractRenewal>();
    public ICollection<EmployeeOffboarding> EmployeeOffboardings { get; set; } = new List<EmployeeOffboarding>();
    public ICollection<AuditLogEntry> AuditLogEntries { get; set; } = new List<AuditLogEntry>();
    public ICollection<Vendor> Vendors { get; set; } = new List<Vendor>();
    public ICollection<CostCenterAccount> CostCenters { get; set; } = new List<CostCenterAccount>();
    public ICollection<BudgetRequest> BudgetRequests { get; set; } = new List<BudgetRequest>();
}
