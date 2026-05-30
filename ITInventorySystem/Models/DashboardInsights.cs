namespace ITInventorySystem.Models;

public class ExecutiveSummaryItem
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Color { get; set; } = "#FF4F8EF7";
}

public class AreaHealthItem
{
    public string AreaName { get; set; } = string.Empty;
    public int TotalAssets { get; set; }
    public int AssetsWithoutResponsible { get; set; }
    public int AssetsWithoutCostCenter { get; set; }
    public int AssetsWithoutPurchaseCost { get; set; }
    public int ExpiringWarranties { get; set; }
    public double ControlCoveragePercentage { get; set; }
    public int OpenIssues { get; set; }
    public string HealthStatus { get; set; } = "Controlada";
    public string HealthColor { get; set; } = "#FF2ECC71";
    public string Summary { get; set; } = string.Empty;
    public double ResponsibilityCoveragePercentage { get; set; }
    public double DocumentationCoveragePercentage { get; set; }
    public double FinancialCoveragePercentage { get; set; }
    public string PriorityAction { get; set; } = string.Empty;
    public string SuggestedOwner { get; set; } = "Lider TI";
    public string NextReviewLabel { get; set; } = "30 dias";
}

public class FollowUpAlertItem
{
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string SuggestedOwner { get; set; } = "Lider TI";
    public string DueLabel { get; set; } = "Hoy";
    public string Priority { get; set; } = "Media";
    public string Action { get; set; } = string.Empty;
    public string Color { get; set; } = "#FFF39C12";
}

public class MonthlyPerformanceItem
{
    public string Label { get; set; } = string.Empty;
    public int AssetsRegistered { get; set; }
    public int DocumentsUploaded { get; set; }
    public int LicenseMovements { get; set; }
    public int BudgetRequests { get; set; }
    public int AuditActions { get; set; }
    public int TotalActions => AssetsRegistered + DocumentsUploaded + LicenseMovements + BudgetRequests + AuditActions;
    public string Summary => $"{TotalActions} gestiones";
}

public class OperationalMilestoneItem
{
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string DueDateLabel { get; set; } = string.Empty;
    public string Owner { get; set; } = "TI";
    public string Detail { get; set; } = string.Empty;
    public string Priority { get; set; } = "Media";
    public string Color { get; set; } = "#FFF39C12";
}

public class CollaboratorGapItem
{
    public string CollaboratorName { get; set; } = string.Empty;
    public string AreaName { get; set; } = "Sin area";
    public bool MissingArea { get; set; }
    public bool MissingEmail { get; set; }
    public bool MissingAssets { get; set; }
    public bool MissingLicenses { get; set; }
    public bool MissingDocuments { get; set; }
    public int AssetsAssigned { get; set; }
    public int LicensesAssigned { get; set; }
    public int DocumentsAvailable { get; set; }
    public int MissingCount { get; set; }
    public string MissingSummary { get; set; } = string.Empty;
    public string SuggestedAction { get; set; } = string.Empty;
}

public class AreaGapSummaryItem
{
    public string AreaName { get; set; } = string.Empty;
    public int TotalCollaborators { get; set; }
    public int WithoutAssets { get; set; }
    public int WithoutLicenses { get; set; }
    public int WithoutDocuments { get; set; }
    public int IncompleteProfiles { get; set; }
    public string Summary { get; set; } = string.Empty;
}
