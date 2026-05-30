namespace ITInventorySystem.Models;

public class AuditLogEntry
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string Area { get; set; } = "TI";
    public string Severity { get; set; } = "Info";
    public string Actor { get; set; } = "Sistema";
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public Company Company { get; set; } = null!;

    public string DisplayTime => OccurredAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
}
