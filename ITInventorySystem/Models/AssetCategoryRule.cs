namespace ITInventorySystem.Models;

public class AssetCategoryRule
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public AssetCategory Category { get; set; }
    public string Prefix { get; set; } = string.Empty;
    public int NextSequence { get; set; } = 1;
    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;
}
