namespace ITInventorySystem.Models;

public class CollaboratorDocumentReference
{
    public string Title { get; set; } = string.Empty;
    public string SourceLabel { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? AssetLabel { get; set; }
    public DateTime ReferenceDate { get; set; } = DateTime.UtcNow;
    public DocumentKind? Kind { get; set; }

    public string Summary =>
        string.IsNullOrWhiteSpace(AssetLabel)
            ? SourceLabel
            : $"{SourceLabel} | {AssetLabel}";
}
