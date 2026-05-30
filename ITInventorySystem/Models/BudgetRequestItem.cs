namespace ITInventorySystem.Models;

public class BudgetRequestItem
{
    public int Id { get; set; }
    public int BudgetRequestId { get; set; }
    public BudgetItemType ItemType { get; set; } = BudgetItemType.Other;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public string? Notes { get; set; }

    public BudgetRequest BudgetRequest { get; set; } = null!;

    public decimal LineTotal => Quantity * UnitPrice;

    public decimal GetLineTotal() => Quantity * UnitPrice;
}
