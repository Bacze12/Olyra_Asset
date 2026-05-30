namespace ITInventorySystem.Models;

public class ContractRenewal
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? AssetId { get; set; }
    public RenewalKind Kind { get; set; } = RenewalKind.Other;
    public string Name { get; set; } = string.Empty;
    public string? VendorName { get; set; }
    public string? ReferenceCode { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime EndDate { get; set; } = DateTime.Today.AddYears(1);
    public int AlertDays { get; set; } = 30;
    public decimal? AnnualCost { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;
    public Asset? Asset { get; set; }

    public bool IsDueSoon => IsActive && EndDate.Date <= DateTime.Today.AddDays(Math.Max(1, AlertDays));
    public string SummaryLabel => Asset == null ? Name : $"{Name} | {Asset.DisplayLabel}";
}
