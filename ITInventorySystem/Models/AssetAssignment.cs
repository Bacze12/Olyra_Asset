namespace ITInventorySystem.Models;

public class AssetAssignment
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public int CompanyId { get; set; }
    public int? EmployeeId { get; set; }
    public int? DepartmentId { get; set; }
    public string AssignedToName { get; set; } = string.Empty;
    public AssignmentKind Kind { get; set; } = AssignmentKind.Standard;
    public string? LocationAtAssignment { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedReturnAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string? Notes { get; set; }
    public string? DeliveryDocumentPath { get; set; }

    public Asset Asset { get; set; } = null!;
    public Company Company { get; set; } = null!;
    public Employee? Employee { get; set; }
    public Department? Department { get; set; }

    public string KindLabel => Kind.ToString();
}
