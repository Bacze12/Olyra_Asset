using System.IO;
using ITInventorySystem.Data;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class DatabaseBackupService : IDatabaseBackupService
{
    private readonly AppDbContext _context;

    public DatabaseBackupService(AppDbContext context)
    {
        _context = context;
    }

    public string GetDefaultBackupFileName()
    {
        return $"itinventory-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db";
    }

    public async Task ExportBackupAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
        {
            throw new InvalidOperationException("Debes indicar una ruta de destino para el respaldo.");
        }

        var dbPath = GetDatabasePath();
        if (!File.Exists(dbPath))
        {
            throw new FileNotFoundException("No se encontro la base de datos local.", dbPath);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        await _context.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(FULL);", cancellationToken).ConfigureAwait(false);
        await _context.Database.CloseConnectionAsync().ConfigureAwait(false);
        File.Copy(dbPath, destinationPath, overwrite: true);
    }

    public async Task RestoreBackupAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            throw new FileNotFoundException("No se encontro el respaldo seleccionado.", sourcePath);
        }

        var dbPath = GetDatabasePath();
        await _context.Database.CloseConnectionAsync().ConfigureAwait(false);
        _context.ChangeTracker.Clear();
        File.Copy(sourcePath, dbPath, overwrite: true);
        cancellationToken.ThrowIfCancellationRequested();
    }

    private string GetDatabasePath()
    {
        var path = _context.Database.GetDbConnection().DataSource;
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("No fue posible resolver la ruta de la base de datos.");
        }

        return path;
    }
}
