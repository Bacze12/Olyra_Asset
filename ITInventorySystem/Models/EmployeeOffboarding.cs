namespace ITInventorySystem.Models;

public class EmployeeOffboarding
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int EmployeeId { get; set; }
    public DateTime PlannedExitDate { get; set; } = DateTime.Today;
    public DateTime InitiatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public bool ReturnedLaptop { get; set; }
    public bool ReturnedPhone { get; set; }
    public bool RecoveredOtherAssets { get; set; }
    public bool ClosedAccounts { get; set; }
    public bool ReleasedLicenses { get; set; }
    public string? AssignedAssetsSummary { get; set; }
    public string? ReleasedLicensesSummary { get; set; }
    public string? Notes { get; set; }

    public Company Company { get; set; } = null!;
    public Employee Employee { get; set; } = null!;

    public bool IsCompleted =>
        ReturnedLaptop &&
        ReturnedPhone &&
        RecoveredOtherAssets &&
        ClosedAccounts &&
        ReleasedLicenses;

    public int CompletionPercent
    {
        get
        {
            var completed = 0;
            completed += ReturnedLaptop ? 1 : 0;
            completed += ReturnedPhone ? 1 : 0;
            completed += RecoveredOtherAssets ? 1 : 0;
            completed += ClosedAccounts ? 1 : 0;
            completed += ReleasedLicenses ? 1 : 0;
            return completed * 20;
        }
    }

    public string StatusLabel => IsCompleted ? "Completado" : "Pendiente";
}
