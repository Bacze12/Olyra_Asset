namespace ITInventorySystem.Models;

public class MaintenanceRecord
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public MaintenanceType MaintenanceType { get; set; } = MaintenanceType.Preventive;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Logged;
    public string Description { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public string? VendorName { get; set; }
    public string? TicketNumber { get; set; }
    public string? Diagnosis { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReturnedAt { get; set; }
    public decimal? Cost { get; set; }
    public DateTime? NextMaintenanceDate { get; set; }
    public string? Notes { get; set; }

    // Navigation property
    public Asset Asset { get; set; } = null!;

    public string StatusLabel => Status.ToString();
}
