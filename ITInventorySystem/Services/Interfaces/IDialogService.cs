namespace ITInventorySystem.Services.Interfaces;

public interface IDialogService
{
    Task ShowMessageAsync(string title, string message);
    Task<bool> ShowConfirmAsync(string title, string message);
    Task ShowErrorAsync(string title, string message);
    Task<string?> ShowSaveFileDialogAsync(string filter = "All files (*.*)|*.*", string defaultFileName = "");
    Task<string?> ShowOpenFileDialogAsync(string filter = "All files (*.*)|*.*");
}
