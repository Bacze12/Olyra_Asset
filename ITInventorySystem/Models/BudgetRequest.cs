namespace ITInventorySystem.Models;

public class BudgetRequest
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? VendorId { get; set; }
    public int? SecondaryVendorId { get; set; }
    public int? CostCenterAccountId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? NeededBy { get; set; }
    public BudgetRequestStatus Status { get; set; } = BudgetRequestStatus.Draft;
    public string CurrencyCode { get; set; } = "CLP";
    public decimal EstimatedTotal { get; set; }
    public decimal? ApprovedTotal { get; set; }
    public string? Notes { get; set; }

    public Company Company { get; set; } = null!;
    public Vendor? Vendor { get; set; }
    public Vendor? SecondaryVendor { get; set; }
    public CostCenterAccount? CostCenterAccount { get; set; }
    public ICollection<BudgetRequestItem> Items { get; set; } = new List<BudgetRequestItem>();
}
