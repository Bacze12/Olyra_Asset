using System.Diagnostics;
using System.IO;
using ITInventorySystem.Services.Interfaces;

namespace ITInventorySystem.Services;

public class DesktopFileLauncherService : IFileLauncherService
{
    public Task OpenAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("No se encontro el archivo solicitado.", filePath);
        }

        Process.Start(new ProcessStartInfo(filePath)
        {
            UseShellExecute = true
        });

        return Task.CompletedTask;
    }

    public Task ShareAsync(string filePath, string? title = null)
    {
        return OpenAsync(filePath);
    }
}
