using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class OperationsService : IOperationsService
{
    private readonly AppDbContext _context;
    private readonly IAuditService _auditService;

    public OperationsService(AppDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<IEnumerable<AssetCategoryRule>> GetCategoryRulesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.AssetCategoryRules
            .AsNoTracking()
            .Where(r => r.CompanyId == companyId)
            .OrderBy(r => r.Category)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<AssetCategoryRule> SaveCategoryRuleAsync(AssetCategoryRule rule, CancellationToken cancellationToken = default)
    {
        var existing = await _context.AssetCategoryRules
            .FirstOrDefaultAsync(r => r.CompanyId == rule.CompanyId && r.Category == rule.Category, cancellationToken)
            .ConfigureAwait(false);

        if (existing == null)
        {
            _context.AssetCategoryRules.Add(rule);
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await _auditService.RecordAsync(
                rule.CompanyId,
                "ReglaCategoria",
                "Crear",
                $"Se creo la regla de numeracion para {rule.Category}.",
                rule.Id,
                $"Prefijo {rule.Prefix.Trim().ToUpperInvariant()} y correlativo {rule.NextSequence}.",
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return rule;
        }

        existing.Prefix = rule.Prefix.Trim();
        existing.NextSequence = rule.NextSequence;
        existing.IsActive = rule.IsActive;
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            existing.CompanyId,
            "ReglaCategoria",
            "Actualizar",
            $"Se actualizo la regla {existing.Category}.",
            existing.Id,
            $"Prefijo {existing.Prefix} y proximo correlativo {existing.NextSequence}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return existing;
    }

    public async Task<IEnumerable<SoftwareLicense>> GetSoftwareLicensesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.SoftwareLicenses
            .AsNoTracking()
            .Where(l => l.CompanyId == companyId)
            .OrderBy(l => l.RenewalDate)
            .ThenBy(l => l.ProductName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<AccessAccount>> GetAccessAccountsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.AccessAccounts
            .AsNoTracking()
            .Include(a => a.Employee)
            .Include(a => a.Asset)
            .Include(a => a.Department)
            .Include(a => a.SoftwareLicense)
            .Where(a => a.CompanyId == companyId)
            .OrderByDescending(a => a.IsEnabled)
            .ThenBy(a => a.DisplayName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<SoftwareLicense> AddSoftwareLicenseAsync(SoftwareLicense license, CancellationToken cancellationToken = default)
    {
        _context.SoftwareLicenses.Add(license);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            license.CompanyId,
            "Licencia",
            "Registrar",
            $"Se registro la licencia {license.ProductName}.",
            license.Id,
            $"{license.SeatsPurchased} asiento(s), proveedor {license.Vendor}, costo anual proyectado CLP {license.GetProjectedAnnualCost():N0}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return license;
    }

    public async Task<SoftwareLicense> UpdateSoftwareLicenseAsync(SoftwareLicense license, CancellationToken cancellationToken = default)
    {
        var existing = await _context.SoftwareLicenses
            .FirstOrDefaultAsync(item => item.Id == license.Id && item.CompanyId == license.CompanyId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la licencia a actualizar.");

        var trackedAssignedSeats = await _context.SoftwareLicenseAssignments
            .Where(item => item.SoftwareLicenseId == existing.Id && item.IsActive)
            .SumAsync(item => item.Quantity, cancellationToken)
            .ConfigureAwait(false);

        if (license.SeatsAssigned < trackedAssignedSeats)
        {
            throw new InvalidOperationException($"No puedes dejar en uso menos de {trackedAssignedSeats} asiento(s), porque ya estan ligados nominalmente.");
        }

        if (license.SeatsAssigned > license.SeatsPurchased)
        {
            throw new InvalidOperationException("Las licencias en uso no pueden superar las licencias totales.");
        }

        existing.ProductName = license.ProductName;
        existing.Vendor = license.Vendor;
        existing.SeatsPurchased = Math.Max(1, license.SeatsPurchased);
        existing.SeatsAssigned = Math.Max(trackedAssignedSeats, license.SeatsAssigned);
        existing.RenewalDate = license.RenewalDate;
        existing.BillingCycle = license.BillingCycle;
        existing.CostPerCycle = license.CostPerCycle;
        existing.AnnualCost = license.AnnualCost;
        existing.CostCenter = license.CostCenter;
        existing.Notes = license.Notes;

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            existing.CompanyId,
            "Licencia",
            "Actualizar",
            $"Se actualizo la licencia {existing.ProductName}.",
            existing.Id,
            $"{existing.SeatsAssigned}/{existing.SeatsPurchased} en uso | costo anual CLP {existing.GetProjectedAnnualCost():N0}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return existing;
    }

    public async Task<IEnumerable<SoftwareLicenseAssignment>> GetSoftwareLicenseAssignmentsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.SoftwareLicenseAssignments
            .AsNoTracking()
            .Include(a => a.SoftwareLicense)
            .Include(a => a.Employee)
            .Include(a => a.Asset)
            .Where(a => a.CompanyId == companyId)
            .OrderByDescending(a => a.IsActive)
            .ThenByDescending(a => a.AssignedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<SoftwareLicenseAssignment> AssignSoftwareLicenseAsync(SoftwareLicenseAssignment assignment, CancellationToken cancellationToken = default)
    {
        if (assignment.Quantity <= 0)
        {
            assignment.Quantity = 1;
        }

        var license = await _context.SoftwareLicenses
            .FirstOrDefaultAsync(l => l.Id == assignment.SoftwareLicenseId && l.CompanyId == assignment.CompanyId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la licencia seleccionada.");

        var trackedAssignedSeats = await _context.SoftwareLicenseAssignments
            .Where(item => item.SoftwareLicenseId == license.Id && item.IsActive)
            .SumAsync(item => item.Quantity, cancellationToken)
            .ConfigureAwait(false);
        var untrackedAssignedSeats = Math.Max(0, license.SeatsAssigned - trackedAssignedSeats);
        var additionalSeatsNeeded = Math.Max(0, assignment.Quantity - untrackedAssignedSeats);

        if (license.SeatsAssigned + additionalSeatsNeeded > license.SeatsPurchased)
        {
            throw new InvalidOperationException("No hay suficientes licencias disponibles para asignar.");
        }

        if (!assignment.EmployeeId.HasValue && !assignment.AssetId.HasValue && string.IsNullOrWhiteSpace(assignment.AssignedToName))
        {
            throw new InvalidOperationException("Debes indicar al menos una persona, un equipo o una referencia manual.");
        }

        if (assignment.EmployeeId.HasValue)
        {
            var employee = await _context.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == assignment.EmployeeId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (employee != null)
            {
                assignment.AssignedToName = employee.FullName;
            }
        }

        if (string.IsNullOrWhiteSpace(assignment.AssignedToName) && assignment.AssetId.HasValue)
        {
            var asset = await _context.Assets
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == assignment.AssetId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (asset != null)
            {
                assignment.AssignedToName = asset.DisplayLabel;
            }
        }

        var normalizedTarget = (assignment.AssignedToName ?? string.Empty).Trim().ToLowerInvariant();
        var existingAssignment = await _context.SoftwareLicenseAssignments
            .FirstOrDefaultAsync(
                item => item.CompanyId == assignment.CompanyId &&
                        item.SoftwareLicenseId == assignment.SoftwareLicenseId &&
                        item.IsActive &&
                        item.EmployeeId == assignment.EmployeeId &&
                        item.AssetId == assignment.AssetId &&
                        (((item.AssignedToName ?? string.Empty).Trim().ToLower()) == normalizedTarget),
                cancellationToken)
            .ConfigureAwait(false);

        if (existingAssignment != null)
        {
            var requestedQuantity = Math.Max(existingAssignment.Quantity, assignment.Quantity);
            var quantityIncrease = Math.Max(0, requestedQuantity - existingAssignment.Quantity);
            var additionalSeatsForExisting = Math.Max(0, quantityIncrease - untrackedAssignedSeats);

            if (license.SeatsAssigned + additionalSeatsForExisting > license.SeatsPurchased)
            {
                throw new InvalidOperationException("No hay suficientes licencias disponibles para ampliar la asignacion.");
            }

            existingAssignment.Quantity = requestedQuantity;
            existingAssignment.AssignedAt = DateTime.UtcNow;
            existingAssignment.AssignedToName = assignment.AssignedToName ?? string.Empty;
            existingAssignment.Notes = string.IsNullOrWhiteSpace(assignment.Notes)
                ? existingAssignment.Notes
                : string.Join(" | ", new[] { existingAssignment.Notes, assignment.Notes }.Where(x => !string.IsNullOrWhiteSpace(x)));

            license.SeatsAssigned += additionalSeatsForExisting;
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            await _auditService.RecordAsync(
                existingAssignment.CompanyId,
                "LicenciaAsignada",
                "Actualizar asignacion",
                $"Se actualizo la asignacion de {license.ProductName}.",
                existingAssignment.Id,
                $"{existingAssignment.Quantity} asiento(s) para {existingAssignment.AssignedToName}.",
                severity: "Info",
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return existingAssignment;
        }

        _context.SoftwareLicenseAssignments.Add(assignment);
        license.SeatsAssigned += additionalSeatsNeeded;
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            assignment.CompanyId,
            "LicenciaAsignada",
            "Asignar",
            $"Se asigno {license.ProductName}.",
            assignment.Id,
            $"{assignment.Quantity} asiento(s) para {assignment.AssignedToName}.",
            severity: "Info",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return assignment;
    }

    public async Task ReleaseSoftwareLicenseAssignmentAsync(int assignmentId, string? reason = null, CancellationToken cancellationToken = default)
    {
        var assignment = await _context.SoftwareLicenseAssignments
            .Include(a => a.SoftwareLicense)
            .FirstOrDefaultAsync(a => a.Id == assignmentId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la asignacion de licencia.");

        if (!assignment.IsActive)
        {
            return;
        }

        assignment.IsActive = false;
        assignment.ReleasedAt = DateTime.UtcNow;
        assignment.ReleasedReason = string.IsNullOrWhiteSpace(reason) ? "Liberacion operativa" : reason.Trim();
        assignment.SoftwareLicense.SeatsAssigned = Math.Max(0, assignment.SoftwareLicense.SeatsAssigned - assignment.Quantity);

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            assignment.CompanyId,
            "LicenciaAsignada",
            "Liberar",
            $"Se libero {assignment.SoftwareLicense.ProductName}.",
            assignment.Id,
            $"{assignment.Quantity} asiento(s) liberados desde {assignment.AssignedToName}.",
            severity: "Info",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<SoftwareLicenseAssignment> ReassignSoftwareLicenseAsync(int sourceAssignmentId, SoftwareLicenseAssignment assignment, CancellationToken cancellationToken = default)
    {
        var sourceAssignment = await _context.SoftwareLicenseAssignments
            .AsNoTracking()
            .Include(a => a.SoftwareLicense)
            .FirstOrDefaultAsync(a => a.Id == sourceAssignmentId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la asignacion origen.");

        await ReleaseSoftwareLicenseAssignmentAsync(
            sourceAssignmentId,
            $"Reasignada desde {sourceAssignment.AssignedToName} a un nuevo destino.",
            cancellationToken).ConfigureAwait(false);

        var created = await AssignSoftwareLicenseAsync(assignment, cancellationToken).ConfigureAwait(false);
        var licenseName = sourceAssignment.SoftwareLicense.ProductName;
        await _auditService.RecordAsync(
            created.CompanyId,
            "LicenciaAsignada",
            "Reasignar",
            $"Se reasigno {licenseName}.",
            created.Id,
            $"Origen {sourceAssignment.AssignedToName} -> destino {created.AssignedToName}.",
            severity: "Info",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return created;
    }

    public async Task<IEnumerable<Employee>> GetCompanyEmployeesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.CompanyId == companyId && e.IsActive)
            .OrderBy(e => e.FirstName)
            .ThenBy(e => e.LastName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<Asset>> GetCompanyAssetsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Assets
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId)
            .OrderBy(a => a.InternalCode)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<MaintenanceRecord>> GetRecentMaintenanceRecordsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.MaintenanceRecords
            .AsNoTracking()
            .Include(m => m.Asset)
            .Where(m => m.Asset.CompanyId == companyId)
            .OrderByDescending(m => m.PerformedAt)
            .Take(25)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<MaintenanceRecord> AddMaintenanceRecordAsync(MaintenanceRecord record, CancellationToken cancellationToken = default)
    {
        _context.MaintenanceRecords.Add(record);

        var asset = await _context.Assets.FirstOrDefaultAsync(a => a.Id == record.AssetId, cancellationToken).ConfigureAwait(false);
        if (asset != null)
        {
            asset.Status = record.Status == MaintenanceStatus.Completed ? AssetStatus.Active : AssetStatus.UnderMaintenance;
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            asset?.CompanyId ?? 0,
            "Mantencion",
            "Registrar",
            $"Se registro una mantencion para {asset?.InternalCode ?? record.AssetId.ToString()}.",
            record.Id,
            $"{record.MaintenanceType} / {record.Status} / costo CLP {record.Cost ?? 0:N0}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return record;
    }

    public async Task<IEnumerable<AssetAssignment>> GetRecentAssignmentsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.AssetAssignments
            .AsNoTracking()
            .Include(a => a.Asset)
            .Include(a => a.Employee)
            .Include(a => a.Department)
            .Where(a => a.CompanyId == companyId)
            .OrderByDescending(a => a.AssignedAt)
            .Take(20)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<AssetAssignment>> GetAssetAssignmentsAsync(int assetId, CancellationToken cancellationToken = default)
    {
        return await _context.AssetAssignments
            .AsNoTracking()
            .Include(a => a.Employee)
            .Include(a => a.Department)
            .Where(a => a.AssetId == assetId)
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task RecordAssignmentAsync(AssetAssignment assignment, CancellationToken cancellationToken = default)
    {
        assignment.Kind = assignment.Kind == default ? AssignmentKind.Standard : assignment.Kind;
        _context.AssetAssignments.Add(assignment);

        var asset = await _context.Assets.FirstOrDefaultAsync(a => a.Id == assignment.AssetId, cancellationToken).ConfigureAwait(false);
        if (asset != null)
        {
            asset.LastAssignedAt = assignment.AssignedAt;
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            assignment.CompanyId,
            "AsignacionActivo",
            "Asignar",
            $"Se registro la asignacion del activo {asset?.InternalCode ?? assignment.AssetId.ToString()}.",
            assignment.Id,
            $"Asignado a {assignment.AssignedToName}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task RecordTemporaryLoanAsync(AssetAssignment assignment, CancellationToken cancellationToken = default)
    {
        assignment.Kind = AssignmentKind.TemporaryLoan;
        await RecordAssignmentAsync(assignment, cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            assignment.CompanyId,
            "PrestamoActivo",
            "Prestar",
            $"Se registro prestamo temporal de activo {assignment.AssetId}.",
            assignment.Id,
            $"Prestado a {assignment.AssignedToName} hasta {assignment.ExpectedReturnAt:yyyy-MM-dd}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task ReturnAssetAssignmentAsync(int assignmentId, string? notes = null, CancellationToken cancellationToken = default)
    {
        var assignment = await _context.AssetAssignments
            .Include(a => a.Asset)
            .FirstOrDefaultAsync(a => a.Id == assignmentId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la asignacion a devolver.");

        if (assignment.ReturnedAt.HasValue)
        {
            return;
        }

        assignment.ReturnedAt = DateTime.UtcNow;
        assignment.Notes = string.IsNullOrWhiteSpace(notes)
            ? assignment.Notes
            : string.Join(" | ", new[] { assignment.Notes, notes }.Where(x => !string.IsNullOrWhiteSpace(x)));

        if (assignment.Asset != null && assignment.Kind == AssignmentKind.TemporaryLoan)
        {
            assignment.Asset.Status = AssetStatus.Active;
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            assignment.CompanyId,
            "PrestamoActivo",
            "Devolver",
            $"Se devolvio el activo {assignment.Asset?.InternalCode ?? assignment.AssetId.ToString()}.",
            assignment.Id,
            assignment.AssignedToName,
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task RetireAssetAsync(int assetId, string reason, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets.FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro el activo a dar de baja.");

        asset.Status = AssetStatus.Retired;
        asset.Notes = string.Join(" | ", new[] { asset.Notes, $"Baja: {reason}".Trim() }.Where(x => !string.IsNullOrWhiteSpace(x)));
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            asset.CompanyId,
            "Activo",
            "Dar de baja",
            $"Se dio de baja el activo {asset.InternalCode}.",
            asset.Id,
            reason,
            severity: "Alta",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<IEnumerable<AssetDocument>> GetRecentDocumentsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.AssetDocuments
            .AsNoTracking()
            .Include(d => d.Asset)
            .Where(d => d.CompanyId == companyId)
            .OrderByDescending(d => d.UploadedAt)
            .Take(20)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<AssetDocument>> GetAssetDocumentsAsync(int assetId, CancellationToken cancellationToken = default)
    {
        return await _context.AssetDocuments
            .AsNoTracking()
            .Where(d => d.AssetId == assetId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<AssetDocument> AddAssetDocumentAsync(AssetDocument document, CancellationToken cancellationToken = default)
    {
        _context.AssetDocuments.Add(document);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            document.CompanyId,
            "DocumentoActivo",
            "Adjuntar",
            $"Se adjunto un documento al activo {document.AssetId}.",
            document.Id,
            $"{document.Kind}: {document.FileName}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return document;
    }

    public async Task<IEnumerable<ContractRenewal>> GetContractRenewalsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.ContractRenewals
            .AsNoTracking()
            .Include(r => r.Asset)
            .Where(r => r.CompanyId == companyId && r.IsActive)
            .OrderBy(r => r.EndDate)
            .Take(30)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<ContractRenewal> AddContractRenewalAsync(ContractRenewal renewal, CancellationToken cancellationToken = default)
    {
        _context.ContractRenewals.Add(renewal);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _auditService.RecordAsync(
            renewal.CompanyId,
            "Renovacion",
            "Registrar",
            $"Se registro {renewal.Name}.",
            renewal.Id,
            $"{renewal.Kind} vence el {renewal.EndDate:yyyy-MM-dd}.",
            severity: renewal.IsDueSoon ? "Alta" : "Info",
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return renewal;
    }

    public async Task<IEnumerable<AssetFinancialInsight>> GetAssetFinancialInsightsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        var assets = await _context.Assets
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId)
            .OrderBy(a => a.InternalCode)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var maintenance = await _context.MaintenanceRecords
            .AsNoTracking()
            .Where(m => m.Asset.CompanyId == companyId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var renewals = await _context.ContractRenewals
            .AsNoTracking()
            .Where(r => r.CompanyId == companyId && r.IsActive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var now = DateTime.Today;
        return assets
            .Select(asset =>
            {
                var assetMaintenance = maintenance.Where(m => m.AssetId == asset.Id).ToList();
                var assetRenewals = renewals.Where(r => r.AssetId == asset.Id).ToList();
                var acquisition = asset.AcquisitionCost ?? 0m;
                var maintenanceAccumulated = assetMaintenance.Sum(m => m.Cost ?? 0m);
                var annualMaintenance = assetMaintenance
                    .Where(m => m.PerformedAt.Date >= now.AddDays(-365))
                    .Sum(m => m.Cost ?? 0m);
                var annualCoverage = assetRenewals.Sum(r => r.AnnualCost ?? 0m);
                var ageInMonths = asset.PurchaseDate.HasValue
                    ? Math.Max(0, ((now.Year - asset.PurchaseDate.Value.Year) * 12) + now.Month - asset.PurchaseDate.Value.Month)
                    : 0;
                var usefulLifeYears = GetUsefulLifeYears(asset.Category);
                var usefulLifeMonths = usefulLifeYears * 12;
                var depreciationRatio = usefulLifeMonths <= 0 ? 1m : Math.Min(1m, ageInMonths / (decimal)usefulLifeMonths);
                var depreciatedValue = acquisition <= 0 ? 0m : Math.Max(0m, acquisition * (1m - depreciationRatio));
                var totalCostOfOwnership = acquisition + maintenanceAccumulated + annualCoverage;
                var replacementThreshold = acquisition > 0m && (maintenanceAccumulated >= acquisition * 0.50m || annualMaintenance >= acquisition * 0.35m);
                var agedAsset = ageInMonths >= usefulLifeMonths;
                var needsReview = replacementThreshold || agedAsset || asset.Status == AssetStatus.UnderMaintenance;

                return new AssetFinancialInsight
                {
                    AssetId = asset.Id,
                    InternalCode = asset.InternalCode,
                    AssetName = asset.Name,
                    Category = asset.Category,
                    Status = asset.Status,
                    PurchaseDate = asset.PurchaseDate,
                    AcquisitionCost = acquisition,
                    MaintenanceAccumulated = maintenanceAccumulated,
                    AnnualOperationalCost = annualMaintenance + annualCoverage,
                    TotalCostOfOwnership = totalCostOfOwnership,
                    DepreciatedValueEstimate = depreciatedValue,
                    AgeInMonths = ageInMonths,
                    NeedsReplacementReview = needsReview,
                    Recommendation = BuildReplacementRecommendation(asset, ageInMonths, usefulLifeMonths, replacementThreshold, annualMaintenance, maintenanceAccumulated)
                };
            })
            .OrderByDescending(i => i.NeedsReplacementReview)
            .ThenByDescending(i => i.TotalCostOfOwnership)
            .ToList();
    }

    public async Task<IEnumerable<EmployeeOffboarding>> GetEmployeeOffboardingsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.EmployeeOffboardings
            .AsNoTracking()
            .Include(o => o.Employee)
            .Where(o => o.CompanyId == companyId)
            .OrderByDescending(o => o.InitiatedAt)
            .Take(25)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<EmployeeOffboarding> RegisterEmployeeOffboardingAsync(EmployeeOffboarding checklist, CancellationToken cancellationToken = default)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == checklist.EmployeeId && e.CompanyId == checklist.CompanyId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro el colaborador seleccionado.");

        var assignedAssets = await _context.Assets
            .Where(a => a.CompanyId == checklist.CompanyId && a.AssignedEmployeeId == checklist.EmployeeId && a.Status != AssetStatus.Retired)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var activeLicenses = await _context.SoftwareLicenseAssignments
            .Include(a => a.SoftwareLicense)
            .Where(a => a.CompanyId == checklist.CompanyId && a.EmployeeId == checklist.EmployeeId && a.IsActive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        checklist.AssignedAssetsSummary = assignedAssets.Count == 0
            ? "Sin activos actualmente asignados"
            : string.Join(", ", assignedAssets.Select(a => a.DisplayLabel).Take(6));

        if (checklist.ReleasedLicenses || activeLicenses.Count == 0)
        {
            foreach (var assignment in activeLicenses.Where(a => a.IsActive))
            {
                assignment.IsActive = false;
                assignment.ReleasedAt = DateTime.UtcNow;
                assignment.ReleasedReason = "Liberacion automatica por salida de colaborador";
                assignment.SoftwareLicense.SeatsAssigned = Math.Max(0, assignment.SoftwareLicense.SeatsAssigned - assignment.Quantity);
            }

            checklist.ReleasedLicenses = true;
        }

        checklist.ReleasedLicensesSummary = activeLicenses.Count == 0
            ? "Sin licencias activas para liberar"
            : string.Join(", ", activeLicenses.Select(a => $"{a.SoftwareLicense.ProductName} x{a.Quantity}").Take(6));

        if (checklist.ReturnedLaptop || checklist.ReturnedPhone || checklist.RecoveredOtherAssets)
        {
            foreach (var asset in assignedAssets)
            {
                asset.AssignedEmployeeId = null;
                asset.LastAssignedAt = DateTime.UtcNow;
                asset.Status = AssetStatus.Active;
                asset.Notes = string.Join(" | ", new[] { asset.Notes, $"Liberado por salida de {employee.FullName}" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            }
        }

        if (checklist.IsCompleted)
        {
            checklist.CompletedAt = DateTime.UtcNow;
            employee.IsActive = false;
        }

        _context.EmployeeOffboardings.Add(checklist);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            checklist.CompanyId,
            "Offboarding",
            checklist.IsCompleted ? "Completar" : "Registrar",
            $"Se registro offboarding para {employee.FullName}.",
            checklist.Id,
            $"Activos: {checklist.AssignedAssetsSummary}. Licencias: {checklist.ReleasedLicensesSummary}.",
            severity: checklist.IsCompleted ? "Alta" : "Media",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return checklist;
    }

    public async Task<IEnumerable<AuditLogEntry>> GetRecentAuditEntriesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _auditService.GetRecentByCompanyAsync(companyId, 25, cancellationToken).ConfigureAwait(false);
    }

    private static int GetUsefulLifeYears(AssetCategory category) =>
        category switch
        {
            AssetCategory.PC => 4,
            AssetCategory.Laptop => 3,
            AssetCategory.NetworkDevice => 5,
            AssetCategory.Printer => 4,
            AssetCategory.Monitor => 4,
            _ => 4
        };

    private static string BuildReplacementRecommendation(
        Asset asset,
        int ageInMonths,
        int usefulLifeMonths,
        bool replacementThreshold,
        decimal annualMaintenance,
        decimal maintenanceAccumulated)
    {
        if (replacementThreshold || (asset.Status == AssetStatus.UnderMaintenance && maintenanceAccumulated > 0))
        {
            return "Revisar reemplazo: el costo de reparacion ya compite con la compra.";
        }

        if (usefulLifeMonths > 0 && ageInMonths >= usefulLifeMonths)
        {
            return "Planificar renovacion: el activo ya cumplio su vida util estimada.";
        }

        if (annualMaintenance > 0)
        {
            return "Mantener en observacion: tiene costo operativo recurrente este ultimo ano.";
        }

        return "Mantener operacion: costo controlado y sin senales fuertes de reemplazo.";
    }
}
