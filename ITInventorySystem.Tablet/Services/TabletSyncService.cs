using System.Text.Json;
using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;

namespace ITInventorySystem.Tablet.Services;

public class TabletSyncService : ISyncBridgeService
{
    private readonly AppDbContext _context;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public TabletSyncService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string> ExportBundleAsync(CancellationToken cancellationToken = default)
    {
        var companies = await _context.Companies.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var assets = await _context.Assets.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var departments = await _context.Departments.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var employees = await _context.Employees.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var accessAccounts = await _context.AccessAccounts.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var licenses = await _context.SoftwareLicenses.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var categoryRules = await _context.AssetCategoryRules.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var costCenters = await _context.CostCenters.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var vendors = await _context.Vendors.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var budgetRequests = await _context.BudgetRequests.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var budgetItems = await _context.BudgetRequestItems.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var assignments = await _context.AssetAssignments.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var licenseAssignments = await _context.SoftwareLicenseAssignments.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var maintenance = await _context.MaintenanceRecords.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var documents = await _context.AssetDocuments.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var renewals = await _context.ContractRenewals.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var offboardings = await _context.EmployeeOffboardings.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        var auditEntries = await _context.AuditLogEntries.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);

        var bundle = new SyncBundle
        {
            ExportedAt = DateTime.UtcNow,
            Device = DeviceInfo.Current.Model,
            Platform = DeviceInfo.Current.Platform.ToString(),
            Companies = companies,
            Departments = departments,
            Employees = employees,
            Assets = assets,
            CategoryRules = categoryRules,
            AccessAccounts = accessAccounts,
            Licenses = licenses,
            LicenseAssignments = licenseAssignments,
            CostCenters = costCenters,
            Vendors = vendors,
            BudgetRequests = budgetRequests,
            BudgetRequestItems = budgetItems,
            Assignments = assignments,
            MaintenanceRecords = maintenance,
            Documents = documents,
            ContractRenewals = renewals,
            EmployeeOffboardings = offboardings,
            AuditEntries = auditEntries
        };

        var folder = Path.Combine(FileSystem.AppDataDirectory, "sync");
        Directory.CreateDirectory(folder);
        var filePath = Path.Combine(folder, $"itinventory-sync-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        var json = JsonSerializer.Serialize(bundle, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, cancellationToken).ConfigureAwait(false);
        return filePath;
    }

    public Task<SyncImportResult> ImportBundleAsync(string filePath, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("La importacion de paquetes USB se realiza desde el escritorio.");
    }

    public async Task ShareBundleAsync(string filePath)
    {
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Sincronizar inventario con PC",
            File = new ShareFile(filePath)
        });
    }
}
