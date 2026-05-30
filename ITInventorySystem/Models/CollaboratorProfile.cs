namespace ITInventorySystem.Models;

public class CollaboratorProfile
{
    public Employee Employee { get; set; } = null!;
    public List<Asset> AssignedAssets { get; set; } = [];
    public List<SoftwareLicenseAssignment> LicenseAssignments { get; set; } = [];
    public List<AccessAccount> AccessAccounts { get; set; } = [];
    public List<CollaboratorDocumentReference> Documents { get; set; } = [];
    public List<EmployeeOffboarding> OffboardingHistory { get; set; } = [];

    public int AssignedAssetsCount => AssignedAssets.Count;
    public int ActiveLicenseAssignmentsCount => LicenseAssignments.Count(item => item.IsActive);
    public int AccessAccountsCount => AccessAccounts.Count;
    public int DocumentsCount => Documents.Count;
    public int OffboardingCount => OffboardingHistory.Count;
}
