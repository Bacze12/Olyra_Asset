using System.IO;
using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class CollaboratorService : ICollaboratorService
{
    private readonly AppDbContext _context;
    private readonly IAuditService _auditService;

    public CollaboratorService(AppDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<IEnumerable<Employee>> GetByCompanyAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Include(employee => employee.Department)
            .Where(employee => employee.CompanyId == companyId)
            .OrderByDescending(employee => employee.IsActive)
            .ThenBy(employee => employee.FirstName)
            .ThenBy(employee => employee.LastName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Departments
            .AsNoTracking()
            .Where(department => department.CompanyId == companyId)
            .OrderBy(department => department.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Department> CreateDepartmentAsync(int companyId, string departmentName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(departmentName))
        {
            throw new InvalidOperationException("Debes escribir el nombre del area antes de crearla.");
        }

        var normalizedName = departmentName.Trim();
        var existing = await _context.Departments
            .FirstOrDefaultAsync(
                department => department.CompanyId == companyId && department.Name.ToLower() == normalizedName.ToLower(),
                cancellationToken)
            .ConfigureAwait(false);

        if (existing != null)
        {
            return existing;
        }

        var departmentToCreate = new Department
        {
            CompanyId = companyId,
            Name = normalizedName,
            Company = null!
        };

        _context.Departments.Add(departmentToCreate);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            companyId,
            "Area",
            "Crear",
            $"Se creo el area {departmentToCreate.Name}.",
            departmentToCreate.Id,
            departmentToCreate.Name,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return departmentToCreate;
    }

    public async Task<IEnumerable<Asset>> GetAssetsAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.Assets
            .AsNoTracking()
            .Where(asset => asset.CompanyId == companyId && asset.Status != AssetStatus.Retired)
            .OrderBy(asset => asset.InternalCode)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IEnumerable<SoftwareLicense>> GetLicensesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return await _context.SoftwareLicenses
            .AsNoTracking()
            .Where(license => license.CompanyId == companyId)
            .OrderBy(license => license.ProductName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Employee> SaveAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(employee.FirstName) && string.IsNullOrWhiteSpace(employee.LastName))
        {
            throw new InvalidOperationException("Debes indicar al menos nombre o apellido para el colaborador.");
        }

        var normalizedEmail = string.IsNullOrWhiteSpace(employee.Email)
            ? null
            : employee.Email.Trim().ToLowerInvariant();

        if (!string.IsNullOrWhiteSpace(normalizedEmail))
        {
            var duplicate = await _context.Employees
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    item => item.CompanyId == employee.CompanyId &&
                            item.Email != null &&
                            item.Email.ToLower() == normalizedEmail &&
                            item.Id != employee.Id,
                    cancellationToken)
                .ConfigureAwait(false);

            if (duplicate != null)
            {
                throw new InvalidOperationException("Ya existe un colaborador con ese correo en la empresa activa.");
            }
        }

        employee.FirstName = employee.FirstName?.Trim() ?? string.Empty;
        employee.LastName = employee.LastName?.Trim() ?? string.Empty;
        employee.Email = normalizedEmail;
        employee.Phone = string.IsNullOrWhiteSpace(employee.Phone) ? null : employee.Phone.Trim();
        employee.Position = string.IsNullOrWhiteSpace(employee.Position) ? null : employee.Position.Trim();

        if (employee.Id == 0)
        {
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            await _auditService.RecordAsync(
                employee.CompanyId,
                "Colaborador",
                "Crear",
                $"Se registro a {employee.FullName}.",
                employee.Id,
                $"Area: {employee.DepartmentId?.ToString() ?? "Sin area"} | correo: {employee.Email ?? "Sin correo"}.",
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return employee;
        }

        var existing = await _context.Employees
            .FirstOrDefaultAsync(item => item.Id == employee.Id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro el colaborador a actualizar.");

        existing.FirstName = employee.FirstName;
        existing.LastName = employee.LastName;
        existing.Email = employee.Email;
        existing.Phone = employee.Phone;
        existing.Position = employee.Position;
        existing.DepartmentId = employee.DepartmentId;
        existing.IsActive = employee.IsActive;

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            existing.CompanyId,
            "Colaborador",
            "Actualizar",
            $"Se actualizo a {existing.FullName}.",
            existing.Id,
            $"Activo: {(existing.IsActive ? "Si" : "No")} | correo: {existing.Email ?? "Sin correo"}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return existing;
    }

    public async Task DeleteAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(item => item.Id == employeeId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro el colaborador seleccionado.");

        var hasAssignedAssets = await _context.Assets
            .AnyAsync(item => item.AssignedEmployeeId == employeeId && item.Status != AssetStatus.Retired, cancellationToken)
            .ConfigureAwait(false);
        var hasLicenseAssignments = await _context.SoftwareLicenseAssignments
            .AnyAsync(item => item.EmployeeId == employeeId, cancellationToken)
            .ConfigureAwait(false);
        var hasOffboardingHistory = await _context.EmployeeOffboardings
            .AnyAsync(item => item.EmployeeId == employeeId, cancellationToken)
            .ConfigureAwait(false);
        var hasAssignmentHistory = await _context.AssetAssignments
            .AnyAsync(item => item.EmployeeId == employeeId, cancellationToken)
            .ConfigureAwait(false);
        var hasAccessAccounts = await _context.AccessAccounts
            .AnyAsync(item => item.EmployeeId == employeeId, cancellationToken)
            .ConfigureAwait(false);

        if (hasAssignedAssets || hasLicenseAssignments || hasOffboardingHistory || hasAssignmentHistory || hasAccessAccounts)
        {
            throw new InvalidOperationException("Este colaborador ya tiene historial o asignaciones. Para mantener trazabilidad, desactivalo en vez de eliminarlo.");
        }

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            employee.CompanyId,
            "Colaborador",
            "Eliminar",
            $"Se elimino a {employee.FullName}.",
            employee.Id,
            employee.Email ?? employee.FullName,
            severity: "Media",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task SetActiveAsync(int employeeId, bool isActive, CancellationToken cancellationToken = default)
    {
        var employee = await _context.Employees
            .FirstOrDefaultAsync(item => item.Id == employeeId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro el colaborador seleccionado.");

        employee.IsActive = isActive;
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            employee.CompanyId,
            "Colaborador",
            isActive ? "Reactivar" : "Desactivar",
            $"{employee.FullName} paso a estado {(isActive ? "activo" : "inactivo")}.",
            employee.Id,
            employee.Email ?? employee.FullName,
            severity: isActive ? "Info" : "Media",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<AccessAccount> SaveAccessAccountAsync(AccessAccount account, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(account.DisplayName))
        {
            throw new InvalidOperationException("Debes indicar un nombre visible para la cuenta.");
        }

        if (string.IsNullOrWhiteSpace(account.AccountIdentifier))
        {
            throw new InvalidOperationException("Debes indicar el correo o identificador de la cuenta.");
        }

        if (!account.EmployeeId.HasValue && !account.AssetId.HasValue && !account.DepartmentId.HasValue)
        {
            throw new InvalidOperationException("Debes ligar la cuenta a un colaborador, equipo o area.");
        }

        account.DisplayName = account.DisplayName.Trim();
        account.AccountIdentifier = account.AccountIdentifier.Trim();
        account.Notes = string.IsNullOrWhiteSpace(account.Notes) ? null : account.Notes.Trim();

        if (account.Id == 0)
        {
            account.CreatedAt = DateTime.UtcNow;
            account.UpdatedAt = DateTime.UtcNow;
            _context.AccessAccounts.Add(account);
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            await _auditService.RecordAsync(
                account.CompanyId,
                "CuentaAcceso",
                "Crear",
                $"Se registro la cuenta {account.DisplayName}.",
                account.Id,
                $"{account.AccountIdentifier} | {account.AccountType} | {account.UsageMode}.",
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return account;
        }

        var existing = await _context.AccessAccounts
            .FirstOrDefaultAsync(item => item.Id == account.Id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la cuenta a actualizar.");

        existing.DisplayName = account.DisplayName;
        existing.AccountIdentifier = account.AccountIdentifier;
        existing.AccountType = account.AccountType;
        existing.UsageMode = account.UsageMode;
        existing.EmployeeId = account.EmployeeId;
        existing.AssetId = account.AssetId;
        existing.DepartmentId = account.DepartmentId;
        existing.SoftwareLicenseId = account.SoftwareLicenseId;
        existing.IsEnabled = account.IsEnabled;
        existing.Notes = account.Notes;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            existing.CompanyId,
            "CuentaAcceso",
            "Actualizar",
            $"Se actualizo la cuenta {existing.DisplayName}.",
            existing.Id,
            $"{existing.AccountIdentifier} | {existing.AccountType} | {existing.UsageMode}.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return existing;
    }

    public async Task DeleteAccessAccountAsync(int accessAccountId, CancellationToken cancellationToken = default)
    {
        var account = await _context.AccessAccounts
            .FirstOrDefaultAsync(item => item.Id == accessAccountId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("No se encontro la cuenta seleccionada.");

        _context.AccessAccounts.Remove(account);
        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _auditService.RecordAsync(
            account.CompanyId,
            "CuentaAcceso",
            "Eliminar",
            $"Se elimino la cuenta {account.DisplayName}.",
            account.Id,
            account.AccountIdentifier,
            severity: "Media",
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<CollaboratorProfile?> GetProfileAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await _context.Employees
            .AsNoTracking()
            .Include(item => item.Department)
            .FirstOrDefaultAsync(item => item.Id == employeeId, cancellationToken)
            .ConfigureAwait(false);

        if (employee == null)
        {
            return null;
        }

        var assignedAssets = await _context.Assets
            .AsNoTracking()
            .Include(asset => asset.Department)
            .Where(asset => asset.AssignedEmployeeId == employeeId && asset.Status != AssetStatus.Retired)
            .OrderBy(asset => asset.InternalCode)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var directAccessAccounts = await _context.AccessAccounts
            .AsNoTracking()
            .Include(item => item.Employee)
            .Include(item => item.Asset)
            .Include(item => item.Department)
            .Include(item => item.SoftwareLicense)
            .Where(item =>
                item.EmployeeId == employeeId ||
                (employee.DepartmentId.HasValue &&
                 item.DepartmentId == employee.DepartmentId &&
                 !item.EmployeeId.HasValue))
            .OrderByDescending(item => item.IsEnabled)
            .ThenBy(item => item.DisplayName)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var relatedAssetIds = directAccessAccounts
            .Where(item => item.AssetId.HasValue)
            .Select(item => item.AssetId!.Value)
            .Except(assignedAssets.Select(item => item.Id))
            .ToList();

        if (relatedAssetIds.Count > 0)
        {
            var relatedAssets = await _context.Assets
                .AsNoTracking()
                .Include(asset => asset.Department)
                .Where(asset => relatedAssetIds.Contains(asset.Id) && asset.Status != AssetStatus.Retired)
                .OrderBy(asset => asset.InternalCode)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            assignedAssets.AddRange(relatedAssets);
        }

        var relevantAssetIds = assignedAssets.Select(item => item.Id).Distinct().ToList();
        var assetRelatedAccounts = relevantAssetIds.Count == 0
            ? []
            : await _context.AccessAccounts
                .AsNoTracking()
                .Include(item => item.Employee)
                .Include(item => item.Asset)
                .Include(item => item.Department)
                .Include(item => item.SoftwareLicense)
                .Where(item => item.AssetId.HasValue && relevantAssetIds.Contains(item.AssetId.Value))
                .OrderByDescending(item => item.IsEnabled)
                .ThenBy(item => item.DisplayName)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        var accessAccounts = directAccessAccounts
            .Concat(assetRelatedAccounts)
            .GroupBy(item => item.Id)
            .Select(group => group.First())
            .OrderByDescending(item => item.IsEnabled)
            .ThenBy(item => item.DisplayName)
            .ToList();

        var licenseAssignments = await _context.SoftwareLicenseAssignments
            .AsNoTracking()
            .Include(item => item.SoftwareLicense)
            .Include(item => item.Asset)
            .Where(item =>
                item.EmployeeId == employeeId ||
                (item.AssetId.HasValue && relevantAssetIds.Contains(item.AssetId.Value)))
            .OrderByDescending(item => item.IsActive)
            .ThenByDescending(item => item.AssignedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var assetDocuments = await _context.AssetDocuments
            .AsNoTracking()
            .Include(item => item.Asset)
            .Where(item => relevantAssetIds.Contains(item.AssetId))
            .OrderByDescending(item => item.UploadedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var assignmentDocuments = await _context.AssetAssignments
            .AsNoTracking()
            .Include(item => item.Asset)
            .Where(item => item.EmployeeId == employeeId && !string.IsNullOrWhiteSpace(item.DeliveryDocumentPath))
            .OrderByDescending(item => item.AssignedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var offboardingHistory = await _context.EmployeeOffboardings
            .AsNoTracking()
            .Include(item => item.Employee)
            .Where(item => item.EmployeeId == employeeId)
            .OrderByDescending(item => item.InitiatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var documents = assetDocuments
            .Select(item => new CollaboratorDocumentReference
            {
                Title = item.FileName,
                SourceLabel = item.Kind.ToString(),
                FilePath = item.FilePath,
                AssetLabel = item.Asset.DisplayLabel,
                ReferenceDate = item.UploadedAt,
                Kind = item.Kind
            })
            .Concat(assignmentDocuments.Select(item => new CollaboratorDocumentReference
            {
                Title = Path.GetFileName(item.DeliveryDocumentPath ?? string.Empty),
                SourceLabel = "Acta de entrega",
                FilePath = item.DeliveryDocumentPath ?? string.Empty,
                AssetLabel = item.Asset.DisplayLabel,
                ReferenceDate = item.AssignedAt,
                Kind = DocumentKind.DeliveryReceipt
            }))
            .Where(item => !string.IsNullOrWhiteSpace(item.FilePath))
            .GroupBy(item => item.FilePath, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderByDescending(item => item.ReferenceDate).First())
            .OrderByDescending(item => item.ReferenceDate)
            .ToList();

        return new CollaboratorProfile
        {
            Employee = employee,
            AssignedAssets = assignedAssets,
            LicenseAssignments = licenseAssignments,
            Documents = documents,
            AccessAccounts = accessAccounts,
            OffboardingHistory = offboardingHistory
        };
    }
}
