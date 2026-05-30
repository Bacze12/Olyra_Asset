namespace ITInventorySystem.Services.Interfaces;

public interface IFileLauncherService
{
    Task OpenAsync(string filePath);
    Task ShareAsync(string filePath, string? title = null);
}
