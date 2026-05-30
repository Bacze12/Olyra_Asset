namespace ITInventorySystem.Models;

public class Site
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;
    public ICollection<Asset> Assets { get; set; } = new List<Asset>();

    public override string ToString()
    {
        return string.IsNullOrWhiteSpace(Code) ? Name : $"{Name} ({Code})";
    }
}
