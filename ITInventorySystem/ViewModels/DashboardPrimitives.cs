namespace ITInventorySystem.ViewModels;

public class BarMetricItem
{
    public required string Label { get; set; }
    public required string ValueText { get; set; }
    public double Percentage { get; set; }
    public string Color { get; set; } = "#FF4F8EF7";
    public string? Description { get; set; }
}

public class AlertFeedItem
{
    public required string Title { get; set; }
    public required string Detail { get; set; }
    public string Severity { get; set; } = "Media";
    public string Color { get; set; } = "#FFF39C12";
}
