using System.IO;
using System.Text.Json;
using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class DesktopSyncBridgeService : ISyncBridgeService
{
    private readonly AppDbContext _context;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public DesktopSyncBridgeService(AppDbContext context)
    {
        _context = context;
    }

    public Task<string> ExportBundleAsync(CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("La exportacion USB se realiza desde la tablet.");
    }

    public async Task<SyncImportResult> ImportBundleAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("No se encontro el archivo de sincronizacion.", filePath);
        }

        var json = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);
        var bundle = JsonSerializer.Deserialize<SyncBundle>(json, JsonOptions)
            ?? throw new InvalidOperationException("El archivo no contiene un paquete de sincronizacion valido.");

        var result = new SyncImportResult();
        var companyMap = new Dictionary<int, int>();
        var departmentMap = new Dictionary<int, int>();
        var employeeMap = new Dictionary<int, int>();
        var vendorMap = new Dictionary<int, int>();
        var costCenterMap = new Dictionary<int, int>();
        var assetMap = new Dictionary<int, int>();
        var licenseMap = new Dictionary<int, int>();
        var accessAccountMap = new Dictionary<int, int>();
        var budgetMap = new Dictionary<int, int>();
        var maintenanceMap = new Dictionary<int, int>();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        var companies = await _context.Companies.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Companies)
        {
            var key = Normalize(source.Code);
            var target = companies.FirstOrDefault(c => Normalize(c.Code) == key);
            if (target == null)
            {
                target = new Company
                {
                    Code = source.Code.Trim(),
                    Name = source.Name.Trim(),
                    Address = source.Address,
                    ContactName = source.ContactName,
                    ContactEmail = source.ContactEmail,
                    ContactPhone = source.ContactPhone,
                    CreatedAt = source.CreatedAt,
                    IsActive = source.IsActive
                };

                _context.Companies.Add(target);
                companies.Add(target);
            }
            else
            {
                target.Name = source.Name.Trim();
                target.Address = source.Address;
                target.ContactName = source.ContactName;
                target.ContactEmail = source.ContactEmail;
                target.ContactPhone = source.ContactPhone;
                target.IsActive = source.IsActive;
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.Companies)
        {
            var target = companies.First(c => Normalize(c.Code) == Normalize(source.Code));
            companyMap[source.Id] = target.Id;
        }
        result.CompaniesProcessed = companyMap.Count;

        var departments = await _context.Departments.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Departments)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var key = $"{companyId}|{Normalize(source.Name)}";
            var target = departments.FirstOrDefault(d => d.CompanyId == companyId && Normalize(d.Name) == Normalize(source.Name));
            if (target == null)
            {
                target = new Department
                {
                    CompanyId = companyId,
                    Name = source.Name.Trim()
                };
                _context.Departments.Add(target);
                departments.Add(target);
            }
            else
            {
                target.Name = source.Name.Trim();
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.Departments)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = departments.First(d => d.CompanyId == companyId && Normalize(d.Name) == Normalize(source.Name));
            departmentMap[source.Id] = target.Id;
        }

        var employees = await _context.Employees.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Employees)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = employees.FirstOrDefault(e => EmployeeKey(e.CompanyId, e.Email, e.FirstName, e.LastName) == EmployeeKey(companyId, source.Email, source.FirstName, source.LastName));
            if (target == null)
            {
                target = new Employee
                {
                    CompanyId = companyId,
                    FirstName = source.FirstName.Trim(),
                    LastName = source.LastName.Trim(),
                    Email = source.Email?.Trim(),
                    Phone = source.Phone?.Trim(),
                    Position = source.Position?.Trim(),
                    IsActive = source.IsActive,
                    DepartmentId = MapNullable(departmentMap, source.DepartmentId)
                };
                _context.Employees.Add(target);
                employees.Add(target);
            }
            else
            {
                target.FirstName = source.FirstName.Trim();
                target.LastName = source.LastName.Trim();
                target.Email = source.Email?.Trim();
                target.Phone = source.Phone?.Trim();
                target.Position = source.Position?.Trim();
                target.IsActive = source.IsActive;
                target.DepartmentId = MapNullable(departmentMap, source.DepartmentId);
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.Employees)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = employees.First(e => EmployeeKey(e.CompanyId, e.Email, e.FirstName, e.LastName) == EmployeeKey(companyId, source.Email, source.FirstName, source.LastName));
            employeeMap[source.Id] = target.Id;
        }

        var vendors = await _context.Vendors.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Vendors)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = vendors.FirstOrDefault(v => v.CompanyId == companyId && Normalize(v.Name) == Normalize(source.Name));
            if (target == null)
            {
                target = new Vendor
                {
                    CompanyId = companyId,
                    Name = source.Name.Trim(),
                    ContactEmail = source.ContactEmail?.Trim(),
                    ContactPhone = source.ContactPhone?.Trim(),
                    Notes = source.Notes?.Trim(),
                    IsPreferred = source.IsPreferred
                };
                _context.Vendors.Add(target);
                vendors.Add(target);
            }
            else
            {
                target.ContactEmail = source.ContactEmail?.Trim();
                target.ContactPhone = source.ContactPhone?.Trim();
                target.Notes = source.Notes?.Trim();
                target.IsPreferred = source.IsPreferred;
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.Vendors)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = vendors.First(v => v.CompanyId == companyId && Normalize(v.Name) == Normalize(source.Name));
            vendorMap[source.Id] = target.Id;
        }

        var costCenters = await _context.CostCenters.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.CostCenters)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = costCenters.FirstOrDefault(c => c.CompanyId == companyId && Normalize(c.Code) == Normalize(source.Code));
            if (target == null)
            {
                target = new CostCenterAccount
                {
                    CompanyId = companyId,
                    Code = source.Code.Trim(),
                    Name = source.Name.Trim(),
                    AnnualBudget = source.AnnualBudget,
                    Notes = source.Notes?.Trim()
                };
                _context.CostCenters.Add(target);
                costCenters.Add(target);
            }
            else
            {
                target.Name = source.Name.Trim();
                target.AnnualBudget = source.AnnualBudget;
                target.Notes = source.Notes?.Trim();
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.CostCenters)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = costCenters.First(c => c.CompanyId == companyId && Normalize(c.Code) == Normalize(source.Code));
            costCenterMap[source.Id] = target.Id;
        }

        var categoryRules = await _context.AssetCategoryRules.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.CategoryRules)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = categoryRules.FirstOrDefault(r => r.CompanyId == companyId && r.Category == source.Category);
            if (target == null)
            {
                target = new AssetCategoryRule
                {
                    CompanyId = companyId,
                    Category = source.Category,
                    Prefix = source.Prefix.Trim(),
                    NextSequence = source.NextSequence,
                    IsActive = source.IsActive
                };
                _context.AssetCategoryRules.Add(target);
                categoryRules.Add(target);
            }
            else
            {
                target.Prefix = source.Prefix.Trim();
                target.NextSequence = Math.Max(target.NextSequence, source.NextSequence);
                target.IsActive = source.IsActive;
            }
        }

        var assets = await _context.Assets.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Assets)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = assets.FirstOrDefault(a => a.CompanyId == companyId && Normalize(a.InternalCode) == Normalize(source.InternalCode));
            if (target == null)
            {
                target = new Asset
                {
                    CompanyId = companyId,
                    InternalCode = source.InternalCode.Trim(),
                    Name = source.Name.Trim(),
                    Brand = source.Brand?.Trim(),
                    Model = source.Model?.Trim(),
                    SerialNumber = source.SerialNumber?.Trim(),
                    Category = source.Category,
                    Status = source.Status,
                    Location = source.Location?.Trim(),
                    CostCenter = ResolveCostCenterCode(source.CostCenter, source.CompanyId, costCenterMap, bundle.CostCenters),
                    AcquisitionCost = source.AcquisitionCost,
                    PurchaseDate = source.PurchaseDate,
                    WarrantyExpiration = source.WarrantyExpiration,
                    LastAssignedAt = source.LastAssignedAt,
                    Notes = source.Notes?.Trim(),
                    AssetSequenceNumber = source.AssetSequenceNumber,
                    DepartmentId = MapNullable(departmentMap, source.DepartmentId),
                    AssignedEmployeeId = MapNullable(employeeMap, source.AssignedEmployeeId),
                    CreatedAt = source.CreatedAt,
                    UpdatedAt = source.UpdatedAt
                };

                _context.Assets.Add(target);
                assets.Add(target);
            }
            else
            {
                target.Name = source.Name.Trim();
                target.Brand = source.Brand?.Trim();
                target.Model = source.Model?.Trim();
                target.SerialNumber = source.SerialNumber?.Trim();
                target.Category = source.Category;
                target.Status = source.Status;
                target.Location = source.Location?.Trim();
                target.CostCenter = ResolveCostCenterCode(source.CostCenter, source.CompanyId, costCenterMap, bundle.CostCenters);
                target.AcquisitionCost = source.AcquisitionCost;
                target.PurchaseDate = source.PurchaseDate;
                target.WarrantyExpiration = source.WarrantyExpiration;
                target.LastAssignedAt = source.LastAssignedAt;
                target.Notes = source.Notes?.Trim();
                target.AssetSequenceNumber = source.AssetSequenceNumber;
                target.DepartmentId = MapNullable(departmentMap, source.DepartmentId);
                target.AssignedEmployeeId = MapNullable(employeeMap, source.AssignedEmployeeId);
                target.UpdatedAt = source.UpdatedAt;
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.Assets)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = assets.First(a => a.CompanyId == companyId && Normalize(a.InternalCode) == Normalize(source.InternalCode));
            assetMap[source.Id] = target.Id;
        }
        result.AssetsProcessed = assetMap.Count;

        var licenses = await _context.SoftwareLicenses.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Licenses)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = licenses.FirstOrDefault(l => LicenseKey(l.CompanyId, l.ProductName, l.Vendor) == LicenseKey(companyId, source.ProductName, source.Vendor));
            if (target == null)
            {
                target = new SoftwareLicense
                {
                    CompanyId = companyId,
                    ProductName = source.ProductName.Trim(),
                    Vendor = source.Vendor.Trim(),
                    LicenseKey = source.LicenseKey?.Trim(),
                    SeatsPurchased = source.SeatsPurchased,
                    SeatsAssigned = source.SeatsAssigned,
                    RenewalDate = source.RenewalDate,
                    BillingCycle = source.BillingCycle,
                    CostPerCycle = source.CostPerCycle,
                    AnnualCost = source.AnnualCost,
                    CostCenter = ResolveCostCenterCode(source.CostCenter, source.CompanyId, costCenterMap, bundle.CostCenters),
                    Notes = source.Notes?.Trim()
                };
                _context.SoftwareLicenses.Add(target);
                licenses.Add(target);
            }
            else
            {
                target.LicenseKey = source.LicenseKey?.Trim();
                target.SeatsPurchased = source.SeatsPurchased;
                target.SeatsAssigned = source.SeatsAssigned;
                target.RenewalDate = source.RenewalDate;
                target.BillingCycle = source.BillingCycle;
                target.CostPerCycle = source.CostPerCycle;
                target.AnnualCost = source.AnnualCost;
                target.CostCenter = ResolveCostCenterCode(source.CostCenter, source.CompanyId, costCenterMap, bundle.CostCenters);
                target.Notes = source.Notes?.Trim();
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.Licenses)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = licenses.First(l => LicenseKey(l.CompanyId, l.ProductName, l.Vendor) == LicenseKey(companyId, source.ProductName, source.Vendor));
            licenseMap[source.Id] = target.Id;
        }
        result.LicensesProcessed = licenseMap.Count;

        var accessAccounts = await _context.AccessAccounts.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.AccessAccounts)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var employeeId = MapNullable(employeeMap, source.EmployeeId);
            var assetId = MapNullable(assetMap, source.AssetId);
            var departmentId = MapNullable(departmentMap, source.DepartmentId);
            var licenseId = MapNullable(licenseMap, source.SoftwareLicenseId);

            var target = accessAccounts.FirstOrDefault(a =>
                AccessAccountKey(a.CompanyId, a.AccountIdentifier, a.EmployeeId, a.AssetId, a.AccountType) ==
                AccessAccountKey(companyId, source.AccountIdentifier, employeeId, assetId, source.AccountType));

            if (target == null)
            {
                target = new AccessAccount
                {
                    CompanyId = companyId,
                    EmployeeId = employeeId,
                    AssetId = assetId,
                    DepartmentId = departmentId,
                    SoftwareLicenseId = licenseId,
                    DisplayName = source.DisplayName.Trim(),
                    AccountIdentifier = source.AccountIdentifier.Trim(),
                    AccountType = source.AccountType,
                    UsageMode = source.UsageMode,
                    IsEnabled = source.IsEnabled,
                    Notes = source.Notes?.Trim(),
                    CreatedAt = source.CreatedAt,
                    UpdatedAt = source.UpdatedAt
                };
                _context.AccessAccounts.Add(target);
                accessAccounts.Add(target);
            }
            else
            {
                target.EmployeeId = employeeId;
                target.AssetId = assetId;
                target.DepartmentId = departmentId;
                target.SoftwareLicenseId = licenseId;
                target.DisplayName = source.DisplayName.Trim();
                target.UsageMode = source.UsageMode;
                target.IsEnabled = source.IsEnabled;
                target.Notes = source.Notes?.Trim();
                target.UpdatedAt = source.UpdatedAt;
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.AccessAccounts)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var employeeId = MapNullable(employeeMap, source.EmployeeId);
            var assetId = MapNullable(assetMap, source.AssetId);
            var target = accessAccounts.First(a =>
                AccessAccountKey(a.CompanyId, a.AccountIdentifier, a.EmployeeId, a.AssetId, a.AccountType) ==
                AccessAccountKey(companyId, source.AccountIdentifier, employeeId, assetId, source.AccountType));
            accessAccountMap[source.Id] = target.Id;
        }
        result.AccessAccountsProcessed = accessAccountMap.Count;

        var budgetRequests = await _context.BudgetRequests.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.BudgetRequests)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = budgetRequests.FirstOrDefault(b => BudgetKey(b.CompanyId, b.Title, b.RequestedBy, b.NeededBy) == BudgetKey(companyId, source.Title, source.RequestedBy, source.NeededBy));
            if (target == null)
            {
                target = new BudgetRequest
                {
                    CompanyId = companyId,
                    VendorId = MapNullable(vendorMap, source.VendorId),
                    CostCenterAccountId = MapNullable(costCenterMap, source.CostCenterAccountId),
                    Title = source.Title.Trim(),
                    RequestedBy = source.RequestedBy.Trim(),
                    Description = source.Description?.Trim(),
                    RequestedAt = source.RequestedAt,
                    NeededBy = source.NeededBy,
                    Status = source.Status,
                    CurrencyCode = source.CurrencyCode.Trim(),
                    EstimatedTotal = source.EstimatedTotal,
                    ApprovedTotal = source.ApprovedTotal,
                    Notes = source.Notes?.Trim()
                };
                _context.BudgetRequests.Add(target);
                budgetRequests.Add(target);
            }
            else
            {
                target.VendorId = MapNullable(vendorMap, source.VendorId);
                target.CostCenterAccountId = MapNullable(costCenterMap, source.CostCenterAccountId);
                target.Description = source.Description?.Trim();
                target.Status = source.Status;
                target.CurrencyCode = source.CurrencyCode.Trim();
                target.EstimatedTotal = source.EstimatedTotal;
                target.ApprovedTotal = source.ApprovedTotal;
                target.Notes = source.Notes?.Trim();
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.BudgetRequests)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = budgetRequests.First(b => BudgetKey(b.CompanyId, b.Title, b.RequestedBy, b.NeededBy) == BudgetKey(companyId, source.Title, source.RequestedBy, source.NeededBy));
            budgetMap[source.Id] = target.Id;
        }

        var budgetItems = await _context.BudgetRequestItems.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.BudgetRequestItems)
        {
            if (!budgetMap.TryGetValue(source.BudgetRequestId, out var budgetRequestId))
            {
                continue;
            }

            var target = budgetItems.FirstOrDefault(i => i.BudgetRequestId == budgetRequestId && Normalize(i.Description) == Normalize(source.Description));
            if (target == null)
            {
                target = new BudgetRequestItem
                {
                    BudgetRequestId = budgetRequestId,
                    ItemType = source.ItemType,
                    Description = source.Description.Trim(),
                    Quantity = source.Quantity,
                    UnitPrice = source.UnitPrice,
                    Notes = source.Notes?.Trim()
                };
                _context.BudgetRequestItems.Add(target);
                budgetItems.Add(target);
            }
            else
            {
                target.ItemType = source.ItemType;
                target.Quantity = source.Quantity;
                target.UnitPrice = source.UnitPrice;
                target.Notes = source.Notes?.Trim();
            }
        }
        result.BudgetsProcessed = budgetMap.Count;

        var maintenanceRecords = await _context.MaintenanceRecords.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.MaintenanceRecords)
        {
            if (!assetMap.TryGetValue(source.AssetId, out var assetId))
            {
                continue;
            }

            var target = maintenanceRecords.FirstOrDefault(m => MaintenanceKey(m.AssetId, m.PerformedAt, m.Description) == MaintenanceKey(assetId, source.PerformedAt, source.Description));
            if (target == null)
            {
                target = new MaintenanceRecord
                {
                    AssetId = assetId,
                    MaintenanceType = source.MaintenanceType,
                    Status = source.Status,
                    Description = source.Description.Trim(),
                    PerformedBy = source.PerformedBy.Trim(),
                    VendorName = source.VendorName?.Trim(),
                    TicketNumber = source.TicketNumber?.Trim(),
                    Diagnosis = source.Diagnosis?.Trim(),
                    ReceivedAt = source.ReceivedAt,
                    PerformedAt = source.PerformedAt,
                    ReturnedAt = source.ReturnedAt,
                    Cost = source.Cost,
                    NextMaintenanceDate = source.NextMaintenanceDate,
                    Notes = source.Notes?.Trim()
                };
                _context.MaintenanceRecords.Add(target);
                maintenanceRecords.Add(target);
            }
            else
            {
                target.MaintenanceType = source.MaintenanceType;
                target.Status = source.Status;
                target.PerformedBy = source.PerformedBy.Trim();
                target.VendorName = source.VendorName?.Trim();
                target.TicketNumber = source.TicketNumber?.Trim();
                target.Diagnosis = source.Diagnosis?.Trim();
                target.ReceivedAt = source.ReceivedAt;
                target.ReturnedAt = source.ReturnedAt;
                target.Cost = source.Cost;
                target.NextMaintenanceDate = source.NextMaintenanceDate;
                target.Notes = source.Notes?.Trim();
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        foreach (var source in bundle.MaintenanceRecords)
        {
            if (!assetMap.TryGetValue(source.AssetId, out var assetId))
            {
                continue;
            }

            var target = maintenanceRecords.First(m => MaintenanceKey(m.AssetId, m.PerformedAt, m.Description) == MaintenanceKey(assetId, source.PerformedAt, source.Description));
            maintenanceMap[source.Id] = target.Id;
        }
        result.MaintenanceProcessed = maintenanceMap.Count;

        var assetAssignments = await _context.AssetAssignments.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Assignments)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId) || !assetMap.TryGetValue(source.AssetId, out var assetId))
            {
                continue;
            }

            var target = assetAssignments.FirstOrDefault(a => AssetAssignmentKey(a.CompanyId, a.AssetId, a.AssignedToName, a.AssignedAt, a.Kind) == AssetAssignmentKey(companyId, assetId, source.AssignedToName, source.AssignedAt, source.Kind));
            if (target == null)
            {
                target = new AssetAssignment
                {
                    CompanyId = companyId,
                    AssetId = assetId,
                    EmployeeId = MapNullable(employeeMap, source.EmployeeId),
                    DepartmentId = MapNullable(departmentMap, source.DepartmentId),
                    AssignedToName = source.AssignedToName.Trim(),
                    Kind = source.Kind,
                    LocationAtAssignment = source.LocationAtAssignment?.Trim(),
                    AssignedAt = source.AssignedAt,
                    ExpectedReturnAt = source.ExpectedReturnAt,
                    ReturnedAt = source.ReturnedAt,
                    Notes = source.Notes?.Trim(),
                    DeliveryDocumentPath = source.DeliveryDocumentPath
                };
                _context.AssetAssignments.Add(target);
                assetAssignments.Add(target);
            }
            else
            {
                target.EmployeeId = MapNullable(employeeMap, source.EmployeeId);
                target.DepartmentId = MapNullable(departmentMap, source.DepartmentId);
                target.ExpectedReturnAt = source.ExpectedReturnAt;
                target.ReturnedAt = source.ReturnedAt;
                target.Notes = source.Notes?.Trim();
                target.DeliveryDocumentPath = source.DeliveryDocumentPath;
            }
        }

        var licenseAssignments = await _context.SoftwareLicenseAssignments.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.LicenseAssignments)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId) || !licenseMap.TryGetValue(source.SoftwareLicenseId, out var licenseId))
            {
                continue;
            }

            var assetId = MapNullable(assetMap, source.AssetId);
            var employeeId = MapNullable(employeeMap, source.EmployeeId);

            var target = licenseAssignments.FirstOrDefault(a => LicenseAssignmentKey(a.CompanyId, a.SoftwareLicenseId, a.EmployeeId, a.AssetId, a.AssignedToName, a.AssignedAt) == LicenseAssignmentKey(companyId, licenseId, employeeId, assetId, source.AssignedToName, source.AssignedAt));
            if (target == null)
            {
                target = new SoftwareLicenseAssignment
                {
                    CompanyId = companyId,
                    SoftwareLicenseId = licenseId,
                    EmployeeId = employeeId,
                    AssetId = assetId,
                    AssignedToName = source.AssignedToName.Trim(),
                    Quantity = source.Quantity,
                    AssignedAt = source.AssignedAt,
                    Notes = source.Notes?.Trim(),
                    IsActive = source.IsActive,
                    ReleasedAt = source.ReleasedAt,
                    ReleasedReason = source.ReleasedReason?.Trim()
                };
                _context.SoftwareLicenseAssignments.Add(target);
                licenseAssignments.Add(target);
            }
            else
            {
                target.Quantity = source.Quantity;
                target.Notes = source.Notes?.Trim();
                target.IsActive = source.IsActive;
                target.ReleasedAt = source.ReleasedAt;
                target.ReleasedReason = source.ReleasedReason?.Trim();
            }
        }
        result.AssignmentsProcessed = bundle.Assignments.Count + bundle.LicenseAssignments.Count;

        var documents = await _context.AssetDocuments.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.Documents)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId) || !assetMap.TryGetValue(source.AssetId, out var assetId))
            {
                continue;
            }

            var target = documents.FirstOrDefault(d => DocumentKey(d.CompanyId, d.AssetId, d.FileName, d.UploadedAt) == DocumentKey(companyId, assetId, source.FileName, source.UploadedAt));
            if (target == null)
            {
                target = new AssetDocument
                {
                    CompanyId = companyId,
                    AssetId = assetId,
                    MaintenanceRecordId = MapNullable(maintenanceMap, source.MaintenanceRecordId),
                    Kind = source.Kind,
                    FileName = source.FileName.Trim(),
                    FilePath = source.FilePath,
                    Notes = source.Notes?.Trim(),
                    UploadedAt = source.UploadedAt
                };
                _context.AssetDocuments.Add(target);
                documents.Add(target);
            }
            else
            {
                target.MaintenanceRecordId = MapNullable(maintenanceMap, source.MaintenanceRecordId);
                target.Kind = source.Kind;
                target.FilePath = source.FilePath;
                target.Notes = source.Notes?.Trim();
            }
        }
        result.DocumentsProcessed = bundle.Documents.Count;

        var renewals = await _context.ContractRenewals.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.ContractRenewals)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var assetId = MapNullable(assetMap, source.AssetId);
            var target = renewals.FirstOrDefault(r => RenewalKey(r.CompanyId, r.Name, r.Kind, r.EndDate, r.ReferenceCode) == RenewalKey(companyId, source.Name, source.Kind, source.EndDate, source.ReferenceCode));
            if (target == null)
            {
                target = new ContractRenewal
                {
                    CompanyId = companyId,
                    AssetId = assetId,
                    Kind = source.Kind,
                    Name = source.Name.Trim(),
                    VendorName = source.VendorName?.Trim(),
                    ReferenceCode = source.ReferenceCode?.Trim(),
                    StartDate = source.StartDate,
                    EndDate = source.EndDate,
                    AlertDays = source.AlertDays,
                    AnnualCost = source.AnnualCost,
                    Notes = source.Notes?.Trim(),
                    IsActive = source.IsActive
                };
                _context.ContractRenewals.Add(target);
                renewals.Add(target);
            }
            else
            {
                target.AssetId = assetId;
                target.VendorName = source.VendorName?.Trim();
                target.ReferenceCode = source.ReferenceCode?.Trim();
                target.StartDate = source.StartDate;
                target.EndDate = source.EndDate;
                target.AlertDays = source.AlertDays;
                target.AnnualCost = source.AnnualCost;
                target.Notes = source.Notes?.Trim();
                target.IsActive = source.IsActive;
            }
        }
        result.RenewalsProcessed = bundle.ContractRenewals.Count;

        var offboardings = await _context.EmployeeOffboardings.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.EmployeeOffboardings)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId) || !employeeMap.TryGetValue(source.EmployeeId, out var employeeId))
            {
                continue;
            }

            var target = offboardings.FirstOrDefault(o => OffboardingKey(o.CompanyId, o.EmployeeId, o.PlannedExitDate, o.InitiatedAt) == OffboardingKey(companyId, employeeId, source.PlannedExitDate, source.InitiatedAt));
            if (target == null)
            {
                target = new EmployeeOffboarding
                {
                    CompanyId = companyId,
                    EmployeeId = employeeId,
                    PlannedExitDate = source.PlannedExitDate,
                    InitiatedAt = source.InitiatedAt,
                    CompletedAt = source.CompletedAt,
                    ReturnedLaptop = source.ReturnedLaptop,
                    ReturnedPhone = source.ReturnedPhone,
                    RecoveredOtherAssets = source.RecoveredOtherAssets,
                    ClosedAccounts = source.ClosedAccounts,
                    ReleasedLicenses = source.ReleasedLicenses,
                    AssignedAssetsSummary = source.AssignedAssetsSummary,
                    ReleasedLicensesSummary = source.ReleasedLicensesSummary,
                    Notes = source.Notes
                };
                _context.EmployeeOffboardings.Add(target);
                offboardings.Add(target);
            }
            else
            {
                target.CompletedAt = source.CompletedAt;
                target.ReturnedLaptop = source.ReturnedLaptop;
                target.ReturnedPhone = source.ReturnedPhone;
                target.RecoveredOtherAssets = source.RecoveredOtherAssets;
                target.ClosedAccounts = source.ClosedAccounts;
                target.ReleasedLicenses = source.ReleasedLicenses;
                target.AssignedAssetsSummary = source.AssignedAssetsSummary;
                target.ReleasedLicensesSummary = source.ReleasedLicensesSummary;
                target.Notes = source.Notes;
            }
        }
        result.OffboardingsProcessed = bundle.EmployeeOffboardings.Count;

        var auditEntries = await _context.AuditLogEntries.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var source in bundle.AuditEntries)
        {
            if (!companyMap.TryGetValue(source.CompanyId, out var companyId))
            {
                continue;
            }

            var target = auditEntries.FirstOrDefault(a => AuditKey(a.CompanyId, a.EntityType, a.Action, a.OccurredAt, a.Summary) == AuditKey(companyId, source.EntityType, source.Action, source.OccurredAt, source.Summary));
            if (target == null)
            {
                target = new AuditLogEntry
                {
                    CompanyId = companyId,
                    EntityType = source.EntityType.Trim(),
                    EntityId = source.EntityId,
                    Action = source.Action.Trim(),
                    Summary = source.Summary.Trim(),
                    Detail = source.Detail?.Trim(),
                    Area = source.Area.Trim(),
                    Severity = source.Severity.Trim(),
                    Actor = source.Actor.Trim(),
                    OccurredAt = source.OccurredAt
                };
                _context.AuditLogEntries.Add(target);
                auditEntries.Add(target);
            }
        }

        await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return result;
    }

    private static string Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();

    private static string EmployeeKey(int companyId, string? email, string? firstName, string? lastName)
    {
        var emailKey = Normalize(email);
        if (!string.IsNullOrWhiteSpace(emailKey))
        {
            return $"{companyId}|EMAIL|{emailKey}";
        }

        return $"{companyId}|NAME|{Normalize($"{firstName} {lastName}")}";
    }

    private static string LicenseKey(int companyId, string productName, string vendor)
        => $"{companyId}|{Normalize(productName)}|{Normalize(vendor)}";

    private static string AccessAccountKey(int companyId, string identifier, int? employeeId, int? assetId, AccessAccountType accountType)
        => $"{companyId}|{Normalize(identifier)}|{employeeId}|{assetId}|{(int)accountType}";

    private static string BudgetKey(int companyId, string title, string requestedBy, DateTime? neededBy)
        => $"{companyId}|{Normalize(title)}|{Normalize(requestedBy)}|{neededBy?.Date:yyyyMMdd}";

    private static string AssetAssignmentKey(int companyId, int assetId, string assignedToName, DateTime assignedAt, AssignmentKind kind)
        => $"{companyId}|{assetId}|{Normalize(assignedToName)}|{assignedAt:O}|{(int)kind}";

    private static string LicenseAssignmentKey(int companyId, int licenseId, int? employeeId, int? assetId, string assignedToName, DateTime assignedAt)
        => $"{companyId}|{licenseId}|{employeeId}|{assetId}|{Normalize(assignedToName)}|{assignedAt:O}";

    private static string MaintenanceKey(int assetId, DateTime performedAt, string description)
        => $"{assetId}|{performedAt:O}|{Normalize(description)}";

    private static string DocumentKey(int companyId, int assetId, string fileName, DateTime uploadedAt)
        => $"{companyId}|{assetId}|{Normalize(fileName)}|{uploadedAt:O}";

    private static string RenewalKey(int companyId, string name, RenewalKind kind, DateTime endDate, string? referenceCode)
        => $"{companyId}|{Normalize(name)}|{(int)kind}|{endDate:yyyyMMdd}|{Normalize(referenceCode)}";

    private static string OffboardingKey(int companyId, int employeeId, DateTime plannedExitDate, DateTime initiatedAt)
        => $"{companyId}|{employeeId}|{plannedExitDate:yyyyMMdd}|{initiatedAt:O}";

    private static string AuditKey(int companyId, string entityType, string action, DateTime occurredAt, string summary)
        => $"{companyId}|{Normalize(entityType)}|{Normalize(action)}|{occurredAt:O}|{Normalize(summary)}";

    private static int? MapNullable(IReadOnlyDictionary<int, int> map, int? sourceId)
        => sourceId.HasValue && map.TryGetValue(sourceId.Value, out var mappedId) ? mappedId : null;

    private static string? ResolveCostCenterCode(string? sourceCode, int sourceCompanyId, IReadOnlyDictionary<int, int> costCenterMap, IReadOnlyCollection<CostCenterAccount> sourceCostCenters)
    {
        if (string.IsNullOrWhiteSpace(sourceCode))
        {
            return null;
        }

        var source = sourceCostCenters.FirstOrDefault(c => c.CompanyId == sourceCompanyId && Normalize(c.Code) == Normalize(sourceCode));
        if (source == null)
        {
            return sourceCode.Trim();
        }

        return source.Code.Trim();
    }
}
