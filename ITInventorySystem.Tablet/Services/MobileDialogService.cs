using ITInventorySystem.Services.Interfaces;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace ITInventorySystem.Tablet.Services;

public class MobileDialogService : IDialogService
{
    public Task ShowMessageAsync(string title, string message)
    {
        return MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var page = GetActivePage();
            if (page != null)
            {
                await page.DisplayAlertAsync(title, message, "Aceptar");
            }
        });
    }

    public Task<bool> ShowConfirmAsync(string title, string message)
    {
        return MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var page = GetActivePage();
            if (page == null)
            {
                return false;
            }

            return await page.DisplayAlertAsync(title, message, "Sí", "No");
        });
    }

    public Task ShowErrorAsync(string title, string message)
    {
        return ShowMessageAsync(title, message);
    }

    public Task<string?> ShowSaveFileDialogAsync(string filter = "All files (*.*)|*.*", string defaultFileName = "")
    {
        var exportsPath = Path.Combine(FileSystem.AppDataDirectory, "exports");
        Directory.CreateDirectory(exportsPath);

        var fileName = string.IsNullOrWhiteSpace(defaultFileName)
            ? $"export-{DateTime.Now:yyyyMMdd-HHmmss}.dat"
            : defaultFileName;

        return Task.FromResult<string?>(Path.Combine(exportsPath, fileName));
    }

    public async Task<string?> ShowOpenFileDialogAsync(string filter = "All files (*.*)|*.*")
    {
        try
        {
            var result = await MainThread.InvokeOnMainThreadAsync(() => FilePicker.Default.PickAsync());
            return result?.FullPath;
        }
        catch
        {
            return null;
        }
    }

    private static Page? GetActivePage()
    {
        return Application.Current?.Windows.FirstOrDefault()?.Page;
    }
}
