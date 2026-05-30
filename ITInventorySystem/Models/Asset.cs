namespace ITInventorySystem.Models;

public class Asset
{
    public int Id { get; set; }
    public string InternalCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? VendorName { get; set; }
    public string? SerialNumber { get; set; }
    public string? Specifications { get; set; }
    public AssetCategory Category { get; set; } = AssetCategory.Other;
    public AssetStatus Status { get; set; } = AssetStatus.Active;
    public string? Location { get; set; }
    public string? CostCenter { get; set; }
    public decimal? AcquisitionCost { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? WarrantyExpiration { get; set; }
    public DateTime? LastAssignedAt { get; set; }
    public string? Notes { get; set; }
    public int? AssetSequenceNumber { get; set; }
    public int CompanyId { get; set; }
    public int? SiteId { get; set; }
    public int? DepartmentId { get; set; }
    public int? AssignedEmployeeId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties — resolved by EF Core via FK; null! suppresses nullable warning
    public Company Company { get; set; } = null!;
    public Site? Site { get; set; }
    public Department? Department { get; set; }
    public Employee? AssignedEmployee { get; set; }
    public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
    public ICollection<AssetAssignment> AssignmentHistory { get; set; } = new List<AssetAssignment>();
    public ICollection<AssetDocument> Documents { get; set; } = new List<AssetDocument>();
    public ICollection<SoftwareLicenseAssignment> SoftwareLicenseAssignments { get; set; } = new List<SoftwareLicenseAssignment>();
    public ICollection<AccessAccount> AccessAccounts { get; set; } = new List<AccessAccount>();

    public string DisplayLabel => string.IsNullOrWhiteSpace(InternalCode) ? Name : $"{InternalCode} - {Name}";
    public override string ToString() => DisplayLabel;
}
