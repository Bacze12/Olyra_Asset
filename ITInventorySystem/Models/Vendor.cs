namespace ITInventorySystem.Models;

public class Vendor
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? Notes { get; set; }
    public bool IsPreferred { get; set; }

    public Company Company { get; set; } = null!;
    public ICollection<BudgetRequest> BudgetRequests { get; set; } = new List<BudgetRequest>();
    public ICollection<BudgetRequest> ReferencedBudgetRequests { get; set; } = new List<BudgetRequest>();

    public override string ToString() => Name;
}
