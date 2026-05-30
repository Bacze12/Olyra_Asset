namespace ITInventorySystem.Models;

public class AccessAccount
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? EmployeeId { get; set; }
    public int? AssetId { get; set; }
    public int? DepartmentId { get; set; }
    public int? SoftwareLicenseId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AccountIdentifier { get; set; } = string.Empty;
    public AccessAccountType AccountType { get; set; } = AccessAccountType.IndividualUser;
    public AccessUsageMode UsageMode { get; set; } = AccessUsageMode.Individual;
    public bool IsEnabled { get; set; } = true;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Company Company { get; set; } = null!;
    public Employee? Employee { get; set; }
    public Asset? Asset { get; set; }
    public Department? Department { get; set; }
    public SoftwareLicense? SoftwareLicense { get; set; }

    public string DisplayTarget
    {
        get
        {
            var parts = new List<string>();
            if (Employee != null)
            {
                parts.Add(Employee.FullName);
            }

            if (Asset != null)
            {
                parts.Add(Asset.DisplayLabel);
            }

            if (parts.Count == 0 && Department != null)
            {
                parts.Add(Department.Name);
            }

            return parts.Count == 0 ? "Sin destino asociado" : string.Join(" / ", parts);
        }
    }

    public string StatusLabel => IsEnabled ? "Habilitada" : "Deshabilitada";
}
