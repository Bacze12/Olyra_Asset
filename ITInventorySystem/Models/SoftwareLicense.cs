namespace ITInventorySystem.Models;

public class SoftwareLicense
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Vendor { get; set; } = string.Empty;
    public string? LicenseKey { get; set; }
    public int SeatsPurchased { get; set; } = 1;
    public int SeatsAssigned { get; set; }
    public DateTime? RenewalDate { get; set; }
    public BillingCycle BillingCycle { get; set; } = BillingCycle.Annual;
    public decimal CostPerCycle { get; set; }
    public decimal AnnualCost { get; set; }
    public string? CostCenter { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Company Company { get; set; } = null!;
    public ICollection<SoftwareLicenseAssignment> Assignments { get; set; } = new List<SoftwareLicenseAssignment>();
    public ICollection<AccessAccount> AccessAccounts { get; set; } = new List<AccessAccount>();
    public int AvailableSeats => Math.Max(0, SeatsPurchased - SeatsAssigned);
    public string UsageSummary => $"{SeatsAssigned} / {SeatsPurchased} en uso";
    public decimal MonthlyEquivalentCost => BillingCycle switch
    {
        BillingCycle.Monthly => CostPerCycle,
        BillingCycle.OneTime => Math.Round(GetProjectedAnnualCost() / 12m, 0),
        _ => Math.Round(GetProjectedAnnualCost() / 12m, 0)
    };
    public string FinancialSummary => $"Mensual aprox.: CLP {MonthlyEquivalentCost:N0} | Anual: CLP {GetProjectedAnnualCost():N0}";

    public decimal GetProjectedAnnualCost()
    {
        return BillingCycle switch
        {
            BillingCycle.Monthly => CostPerCycle * 12,
            BillingCycle.OneTime => CostPerCycle,
            _ => CostPerCycle > 0 ? CostPerCycle : AnnualCost
        };
    }

    public override string ToString() => $"{ProductName} ({UsageSummary})";
}
