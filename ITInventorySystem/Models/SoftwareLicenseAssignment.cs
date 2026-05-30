namespace ITInventorySystem.Models;

public class SoftwareLicenseAssignment
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int SoftwareLicenseId { get; set; }
    public int? EmployeeId { get; set; }
    public int? AssetId { get; set; }
    public string AssignedToName { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ReleasedAt { get; set; }
    public string? ReleasedReason { get; set; }

    public Company Company { get; set; } = null!;
    public SoftwareLicense SoftwareLicense { get; set; } = null!;
    public Employee? Employee { get; set; }
    public Asset? Asset { get; set; }

    public string TargetSummary
    {
        get
        {
            if (Employee != null && Asset != null)
            {
                return $"{Employee.FullName} / {Asset.InternalCode}";
            }

            if (Employee != null)
            {
                return Employee.FullName;
            }

            if (Asset != null)
            {
                return $"{Asset.InternalCode} - {Asset.Name}";
            }

            return AssignedToName;
        }
    }

    public string StatusLabel => IsActive ? "Activa" : "Liberada";
}
