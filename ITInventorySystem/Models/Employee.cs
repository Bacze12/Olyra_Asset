namespace ITInventorySystem.Models;

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Position { get; set; }
    public int? DepartmentId { get; set; }
    public int CompanyId { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public Department? Department { get; set; }
    public Company Company { get; set; } = null!;
    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    public ICollection<AccessAccount> AccessAccounts { get; set; } = new List<AccessAccount>();
    public ICollection<EmployeeOffboarding> OffboardingHistory { get; set; } = new List<EmployeeOffboarding>();

    public override string ToString() => FullName;
}
