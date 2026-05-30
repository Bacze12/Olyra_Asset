using ITInventorySystem.Services.Interfaces;
using Microsoft.Maui.ApplicationModel;

namespace ITInventorySystem.Tablet.Services;

public class MobileFileLauncherService : IFileLauncherService
{
    public async Task OpenAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new FileNotFoundException("No se encontro el archivo solicitado.", filePath);
        }

        await Launcher.Default.OpenAsync(new OpenFileRequest
        {
            File = new ReadOnlyFile(filePath)
        });
    }

    public async Task ShareAsync(string filePath, string? title = null)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new FileNotFoundException("No se encontro el archivo solicitado.", filePath);
        }

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = title ?? "Compartir archivo",
            File = new ShareFile(filePath)
        });
    }
}
