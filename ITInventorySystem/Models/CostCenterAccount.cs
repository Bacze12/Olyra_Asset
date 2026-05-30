namespace ITInventorySystem.Models;

public class CostCenterAccount
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal AnnualBudget { get; set; }
    public string? Notes { get; set; }

    public Company Company { get; set; } = null!;
    public ICollection<BudgetRequest> BudgetRequests { get; set; } = new List<BudgetRequest>();
    public string DisplayLabel => string.IsNullOrWhiteSpace(Name) ? Code : $"{Name} ({Code})";
    public string UsageHint =>
        Code.Contains("CAPEX", StringComparison.OrdinalIgnoreCase)
            ? "Inversion TI: compras, implementaciones y proyectos"
            : Code.Contains("OPEX", StringComparison.OrdinalIgnoreCase)
                ? "Operacion TI: servicios, soporte y gastos recurrentes"
                : "Centro de costo TI";

    public override string ToString() => string.IsNullOrWhiteSpace(Name) ? Code : $"{Code} - {Name}";
}
