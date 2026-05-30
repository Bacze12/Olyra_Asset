namespace ITInventorySystem.Models;

public class AssetDocument
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public int CompanyId { get; set; }
    public int? MaintenanceRecordId { get; set; }
    public DocumentKind Kind { get; set; } = DocumentKind.Other;
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Asset Asset { get; set; } = null!;
    public Company Company { get; set; } = null!;
    public MaintenanceRecord? MaintenanceRecord { get; set; }
}
