namespace ITInventorySystem.Models;

public class AssetFinancialInsight
{
    public int AssetId { get; set; }
    public string InternalCode { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public AssetCategory Category { get; set; } = AssetCategory.Other;
    public AssetStatus Status { get; set; } = AssetStatus.Active;
    public DateTime? PurchaseDate { get; set; }
    public decimal AcquisitionCost { get; set; }
    public decimal MaintenanceAccumulated { get; set; }
    public decimal AnnualOperationalCost { get; set; }
    public decimal TotalCostOfOwnership { get; set; }
    public decimal DepreciatedValueEstimate { get; set; }
    public int AgeInMonths { get; set; }
    public bool NeedsReplacementReview { get; set; }
    public string Recommendation { get; set; } = string.Empty;

    public string FinancialSummary =>
        $"Compra CLP {AcquisitionCost:N0} | Mant. CLP {MaintenanceAccumulated:N0} | TCO CLP {TotalCostOfOwnership:N0}";
}
