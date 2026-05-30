using System.Data.Common;
using ITInventorySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Data;

public class DatabaseInitializer
{
    public static async Task InitializeAsync(AppDbContext context)
    {
        await context.Database.EnsureCreatedAsync().ConfigureAwait(false);
        await EnsureSchemaUpgradesAsync(context).ConfigureAwait(false);

        if (!await context.Companies.AnyAsync().ConfigureAwait(false))
        {
            var defaultCompany = new Company
            {
                Name = "Default Company",
                Code = "DEFAULT",
                Address = "123 Main Street",
                ContactName = "Admin",
                ContactEmail = "admin@company.com",
                ContactPhone = "+1-555-0100",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Companies.Add(defaultCompany);
            await context.SaveChangesAsync().ConfigureAwait(false);

            var departments = new List<Department>
            {
                new() { Name = "IT", CompanyId = defaultCompany.Id },
                new() { Name = "Operations", CompanyId = defaultCompany.Id },
                new() { Name = "Administration", CompanyId = defaultCompany.Id }
            };

            context.Departments.AddRange(departments);
            await context.SaveChangesAsync().ConfigureAwait(false);

            var sites = new List<Site>
            {
                new() { Name = "Casa matriz", Code = "HQ", CompanyId = defaultCompany.Id, IsActive = true },
                new() { Name = "Planta", Code = "PLT", CompanyId = defaultCompany.Id, IsActive = true },
                new() { Name = "Data center", Code = "DC", CompanyId = defaultCompany.Id, IsActive = true }
            };

            context.Sites.AddRange(sites);
            await context.SaveChangesAsync().ConfigureAwait(false);

            var employees = new List<Employee>
            {
                new() { FirstName = "John", LastName = "Smith", Email = "john.smith@company.com", Position = "IT Manager", CompanyId = defaultCompany.Id, DepartmentId = departments[0].Id, IsActive = true },
                new() { FirstName = "Jane", LastName = "Doe", Email = "jane.doe@company.com", Position = "Operations Manager", CompanyId = defaultCompany.Id, DepartmentId = departments[1].Id, IsActive = true },
                new() { FirstName = "Bob", LastName = "Johnson", Email = "bob.johnson@company.com", Position = "Administrator", CompanyId = defaultCompany.Id, DepartmentId = departments[2].Id, IsActive = true }
            };

            context.Employees.AddRange(employees);
            await context.SaveChangesAsync().ConfigureAwait(false);

            var rules = new List<AssetCategoryRule>
            {
                new() { CompanyId = defaultCompany.Id, Category = AssetCategory.PC, Prefix = "PC", NextSequence = 11 },
                new() { CompanyId = defaultCompany.Id, Category = AssetCategory.Laptop, Prefix = "LTP", NextSequence = 21 },
                new() { CompanyId = defaultCompany.Id, Category = AssetCategory.Printer, Prefix = "PRN", NextSequence = 6 },
                new() { CompanyId = defaultCompany.Id, Category = AssetCategory.Monitor, Prefix = "MON", NextSequence = 12 },
                new() { CompanyId = defaultCompany.Id, Category = AssetCategory.NetworkDevice, Prefix = "NET", NextSequence = 8 },
                new() { CompanyId = defaultCompany.Id, Category = AssetCategory.Other, Prefix = "OTH", NextSequence = 4 }
            };
            context.AssetCategoryRules.AddRange(rules);
            await context.SaveChangesAsync().ConfigureAwait(false);

            var assets = new List<Asset>
            {
                new()
                {
                    InternalCode = "DEFAULT-PC-00010",
                    AssetSequenceNumber = 10,
                    Name = "Dell OptiPlex Desktop",
                    Brand = "Dell",
                    Model = "OptiPlex 7090",
                    SerialNumber = "ABC123456",
                    Category = AssetCategory.PC,
                    Status = AssetStatus.Active,
                    SiteId = sites[0].Id,
                    Location = "Building A, Room 101",
                    CostCenter = "MINING-OPS-IT",
                    AcquisitionCost = 1250m,
                    PurchaseDate = new DateTime(2023, 1, 15),
                    WarrantyExpiration = new DateTime(2026, 1, 15),
                    LastAssignedAt = DateTime.UtcNow.AddMonths(-7),
                    Notes = "Main workstation",
                    CompanyId = defaultCompany.Id,
                    DepartmentId = departments[0].Id,
                    AssignedEmployeeId = employees[0].Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new()
                {
                    InternalCode = "DEFAULT-LTP-00020",
                    AssetSequenceNumber = 20,
                    Name = "MacBook Pro",
                    Brand = "Apple",
                    Model = "14-inch M3",
                    SerialNumber = "XYZ789012",
                    Category = AssetCategory.Laptop,
                    Status = AssetStatus.Active,
                    SiteId = sites[0].Id,
                    Location = "Building A, Room 205",
                    CostCenter = "MINING-OPS-ENG",
                    AcquisitionCost = 2400m,
                    PurchaseDate = new DateTime(2023, 6, 20),
                    WarrantyExpiration = new DateTime(2025, 6, 20),
                    LastAssignedAt = DateTime.UtcNow.AddMonths(-3),
                    Notes = "Portable workstation",
                    CompanyId = defaultCompany.Id,
                    DepartmentId = departments[0].Id,
                    AssignedEmployeeId = employees[1].Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new()
                {
                    InternalCode = "DEFAULT-PRN-00005",
                    AssetSequenceNumber = 5,
                    Name = "HP LaserJet Pro Printer",
                    Brand = "HP",
                    Model = "M428fdw",
                    SerialNumber = "PRT456789",
                    Category = AssetCategory.Printer,
                    Status = AssetStatus.Active,
                    SiteId = sites[1].Id,
                    Location = "Building A, Floor 2",
                    CostCenter = "ADMIN",
                    AcquisitionCost = 700m,
                    PurchaseDate = new DateTime(2022, 11, 10),
                    WarrantyExpiration = new DateTime(2025, 11, 10),
                    Notes = "Network printer",
                    CompanyId = defaultCompany.Id,
                    DepartmentId = departments[1].Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new()
                {
                    InternalCode = "DEFAULT-MON-00011",
                    AssetSequenceNumber = 11,
                    Name = "Dell Monitor 27 inch",
                    Brand = "Dell",
                    Model = "S2721DGF",
                    SerialNumber = "MON234567",
                    Category = AssetCategory.Monitor,
                    Status = AssetStatus.UnderMaintenance,
                    SiteId = sites[1].Id,
                    Location = "Building B, Room 301",
                    CostCenter = "PROCESS-CTRL",
                    AcquisitionCost = 390m,
                    PurchaseDate = new DateTime(2023, 3, 5),
                    WarrantyExpiration = new DateTime(2026, 3, 5),
                    Notes = "Display issue reported",
                    CompanyId = defaultCompany.Id,
                    DepartmentId = departments[2].Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new()
                {
                    InternalCode = "DEFAULT-NET-00007",
                    AssetSequenceNumber = 7,
                    Name = "Cisco Network Switch",
                    Brand = "Cisco",
                    Model = "Catalyst 2960X",
                    SerialNumber = "NET567890",
                    Category = AssetCategory.NetworkDevice,
                    Status = AssetStatus.Active,
                    SiteId = sites[2].Id,
                    Location = "Data Center",
                    CostCenter = "INFRA-NOC",
                    AcquisitionCost = 1800m,
                    PurchaseDate = new DateTime(2022, 8, 12),
                    WarrantyExpiration = new DateTime(2025, 8, 12),
                    Notes = "Core switch",
                    CompanyId = defaultCompany.Id,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            context.Assets.AddRange(assets);
            await context.SaveChangesAsync().ConfigureAwait(false);

            var maintenanceRecords = new List<MaintenanceRecord>
            {
                new()
                {
                    AssetId = assets[0].Id,
                    MaintenanceType = MaintenanceType.Preventive,
                    Description = "Regular system update and cleanup",
                    PerformedBy = "IT Support",
                    PerformedAt = DateTime.UtcNow.AddDays(-30),
                    Cost = 0,
                    NextMaintenanceDate = DateTime.UtcNow.AddMonths(3),
                    Notes = "System running optimally"
                },
                new()
                {
                    AssetId = assets[1].Id,
                    MaintenanceType = MaintenanceType.Corrective,
                    Description = "Fixed battery charging issue",
                    PerformedBy = "Apple Service",
                    PerformedAt = DateTime.UtcNow.AddDays(-15),
                    Cost = 150,
                    NextMaintenanceDate = DateTime.UtcNow.AddMonths(6),
                    Notes = "Battery replaced"
                }
            };
            context.MaintenanceRecords.AddRange(maintenanceRecords);

            var assignments = new List<AssetAssignment>
            {
                new()
                {
                    AssetId = assets[0].Id,
                    CompanyId = defaultCompany.Id,
                    EmployeeId = employees[0].Id,
                    DepartmentId = departments[0].Id,
                    AssignedToName = employees[0].FullName,
                    LocationAtAssignment = assets[0].Location,
                    AssignedAt = DateTime.UtcNow.AddMonths(-7),
                    Notes = "Primary workstation delivery"
                },
                new()
                {
                    AssetId = assets[1].Id,
                    CompanyId = defaultCompany.Id,
                    EmployeeId = employees[1].Id,
                    DepartmentId = departments[0].Id,
                    AssignedToName = employees[1].FullName,
                    LocationAtAssignment = assets[1].Location,
                    AssignedAt = DateTime.UtcNow.AddMonths(-3),
                    Notes = "Engineering laptop handoff"
                }
            };
            context.AssetAssignments.AddRange(assignments);

            var licenses = new List<SoftwareLicense>
            {
                new()
                {
                    CompanyId = defaultCompany.Id,
                    ProductName = "Microsoft 365 E3",
                    Vendor = "Microsoft",
                    SeatsPurchased = 50,
                    SeatsAssigned = 42,
                    RenewalDate = DateTime.UtcNow.AddDays(25),
                    BillingCycle = BillingCycle.Monthly,
                    CostPerCycle = 600m,
                    AnnualCost = 7200m,
                    CostCenter = "CORP-SAAS",
                    Notes = "Corporate email and office suite"
                },
                new()
                {
                    CompanyId = defaultCompany.Id,
                    ProductName = "AutoCAD",
                    Vendor = "Autodesk",
                    SeatsPurchased = 8,
                    SeatsAssigned = 6,
                    RenewalDate = DateTime.UtcNow.AddDays(70),
                    BillingCycle = BillingCycle.Annual,
                    CostPerCycle = 9600m,
                    AnnualCost = 9600m,
                    CostCenter = "ENGINEERING",
                    Notes = "Design workstations"
                }
            };
            context.SoftwareLicenses.AddRange(licenses);

            var documents = new List<AssetDocument>
            {
                new()
                {
                    AssetId = assets[0].Id,
                    CompanyId = defaultCompany.Id,
                    Kind = DocumentKind.DeliveryReceipt,
                    FileName = "delivery-desktop-john.pdf",
                    FilePath = @"C:\ITInventory\docs\delivery-desktop-john.pdf",
                    Notes = "Signed handover form"
                },
                new()
                {
                    AssetId = assets[1].Id,
                    CompanyId = defaultCompany.Id,
                    Kind = DocumentKind.Warranty,
                    FileName = "macbook-warranty.pdf",
                    FilePath = @"C:\ITInventory\docs\macbook-warranty.pdf",
                    Notes = "Vendor warranty document"
                }
            };
            context.AssetDocuments.AddRange(documents);

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        await EnsureSiteSeedDataAsync(context).ConfigureAwait(false);
        await EnsureBudgetSeedDataAsync(context).ConfigureAwait(false);
        await EnsureOperationsSeedDataAsync(context).ConfigureAwait(false);
    }

    private static async Task EnsureSchemaUpgradesAsync(AppDbContext context)
    {
        var connection = context.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync().ConfigureAwait(false);
        }

        await EnsureAssetColumnAsync(connection, "CostCenter", "TEXT NULL").ConfigureAwait(false);
        await EnsureAssetColumnAsync(connection, "AcquisitionCost", "TEXT NULL").ConfigureAwait(false);
        await EnsureAssetColumnAsync(connection, "LastAssignedAt", "TEXT NULL").ConfigureAwait(false);
        await EnsureAssetColumnAsync(connection, "AssetSequenceNumber", "INTEGER NULL").ConfigureAwait(false);
        await EnsureAssetColumnAsync(connection, "VendorName", "TEXT NULL").ConfigureAwait(false);
        await EnsureAssetColumnAsync(connection, "Specifications", "TEXT NULL").ConfigureAwait(false);
        await EnsureAssetColumnAsync(connection, "SiteId", "INTEGER NULL").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS Sites (
                Id INTEGER NOT NULL CONSTRAINT PK_Sites PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Code TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Sites_CompanyId_Name
            ON Sites (CompanyId, Name);
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS AssetCategoryRules (
                Id INTEGER NOT NULL CONSTRAINT PK_AssetCategoryRules PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                Category INTEGER NOT NULL,
                Prefix TEXT NOT NULL,
                NextSequence INTEGER NOT NULL,
                IsActive INTEGER NOT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE UNIQUE INDEX IF NOT EXISTS IX_AssetCategoryRules_CompanyId_Category
            ON AssetCategoryRules (CompanyId, Category);
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS SoftwareLicenses (
                Id INTEGER NOT NULL CONSTRAINT PK_SoftwareLicenses PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                ProductName TEXT NOT NULL,
                Vendor TEXT NOT NULL,
                LicenseKey TEXT NULL,
                SeatsPurchased INTEGER NOT NULL,
                SeatsAssigned INTEGER NOT NULL,
                RenewalDate TEXT NULL,
                BillingCycle INTEGER NOT NULL DEFAULT 1,
                CostPerCycle TEXT NOT NULL DEFAULT '0',
                AnnualCost TEXT NOT NULL,
                CostCenter TEXT NULL,
                Notes TEXT NULL,
                CreatedAt TEXT NOT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await EnsureTableColumnAsync(connection, "SoftwareLicenses", "BillingCycle", "INTEGER NOT NULL DEFAULT 1").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "SoftwareLicenses", "CostPerCycle", "TEXT NOT NULL DEFAULT '0'").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS AssetAssignments (
                Id INTEGER NOT NULL CONSTRAINT PK_AssetAssignments PRIMARY KEY AUTOINCREMENT,
                AssetId INTEGER NOT NULL,
                CompanyId INTEGER NOT NULL,
                EmployeeId INTEGER NULL,
                DepartmentId INTEGER NULL,
                AssignedToName TEXT NOT NULL,
                Kind INTEGER NOT NULL DEFAULT 0,
                LocationAtAssignment TEXT NULL,
                AssignedAt TEXT NOT NULL,
                ExpectedReturnAt TEXT NULL,
                ReturnedAt TEXT NULL,
                Notes TEXT NULL,
                DeliveryDocumentPath TEXT NULL,
                FOREIGN KEY (AssetId) REFERENCES Assets (Id) ON DELETE CASCADE,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE,
                FOREIGN KEY (EmployeeId) REFERENCES Employees (Id) ON DELETE SET NULL,
                FOREIGN KEY (DepartmentId) REFERENCES Departments (Id) ON DELETE SET NULL
            );
            """).ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "AssetAssignments", "Kind", "INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "AssetAssignments", "ExpectedReturnAt", "TEXT NULL").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS AssetDocuments (
                Id INTEGER NOT NULL CONSTRAINT PK_AssetDocuments PRIMARY KEY AUTOINCREMENT,
                AssetId INTEGER NOT NULL,
                CompanyId INTEGER NOT NULL,
                MaintenanceRecordId INTEGER NULL,
                Kind INTEGER NOT NULL,
                FileName TEXT NOT NULL,
                FilePath TEXT NOT NULL,
                Notes TEXT NULL,
                UploadedAt TEXT NOT NULL,
                FOREIGN KEY (AssetId) REFERENCES Assets (Id) ON DELETE CASCADE,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE,
                FOREIGN KEY (MaintenanceRecordId) REFERENCES MaintenanceRecords (Id) ON DELETE SET NULL
            );
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS SoftwareLicenseAssignments (
                Id INTEGER NOT NULL CONSTRAINT PK_SoftwareLicenseAssignments PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                SoftwareLicenseId INTEGER NOT NULL,
                EmployeeId INTEGER NULL,
                AssetId INTEGER NULL,
                AssignedToName TEXT NOT NULL,
                Quantity INTEGER NOT NULL DEFAULT 1,
                AssignedAt TEXT NOT NULL,
                Notes TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                ReleasedAt TEXT NULL,
                ReleasedReason TEXT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE,
                FOREIGN KEY (SoftwareLicenseId) REFERENCES SoftwareLicenses (Id) ON DELETE CASCADE,
                FOREIGN KEY (EmployeeId) REFERENCES Employees (Id) ON DELETE SET NULL,
                FOREIGN KEY (AssetId) REFERENCES Assets (Id) ON DELETE SET NULL
            );
            """).ConfigureAwait(false);

        await EnsureTableColumnAsync(connection, "SoftwareLicenseAssignments", "ReleasedAt", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "SoftwareLicenseAssignments", "ReleasedReason", "TEXT NULL").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS AccessAccounts (
                Id INTEGER NOT NULL CONSTRAINT PK_AccessAccounts PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                EmployeeId INTEGER NULL,
                AssetId INTEGER NULL,
                DepartmentId INTEGER NULL,
                SoftwareLicenseId INTEGER NULL,
                DisplayName TEXT NOT NULL,
                AccountIdentifier TEXT NOT NULL,
                AccountType INTEGER NOT NULL DEFAULT 0,
                UsageMode INTEGER NOT NULL DEFAULT 0,
                IsEnabled INTEGER NOT NULL DEFAULT 1,
                Notes TEXT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE,
                FOREIGN KEY (EmployeeId) REFERENCES Employees (Id) ON DELETE SET NULL,
                FOREIGN KEY (AssetId) REFERENCES Assets (Id) ON DELETE SET NULL,
                FOREIGN KEY (DepartmentId) REFERENCES Departments (Id) ON DELETE SET NULL,
                FOREIGN KEY (SoftwareLicenseId) REFERENCES SoftwareLicenses (Id) ON DELETE SET NULL
            );
            """).ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "AccessAccounts", "DepartmentId", "INTEGER NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "AccessAccounts", "SoftwareLicenseId", "INTEGER NULL").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS AuditLogEntries (
                Id INTEGER NOT NULL CONSTRAINT PK_AuditLogEntries PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                EntityType TEXT NOT NULL,
                EntityId INTEGER NULL,
                Action TEXT NOT NULL,
                Summary TEXT NOT NULL,
                Detail TEXT NULL,
                Area TEXT NOT NULL DEFAULT 'TI',
                Severity TEXT NOT NULL DEFAULT 'Info',
                Actor TEXT NOT NULL DEFAULT 'Sistema',
                OccurredAt TEXT NOT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE INDEX IF NOT EXISTS IX_AuditLogEntries_CompanyId_OccurredAt
            ON AuditLogEntries (CompanyId, OccurredAt);
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS Vendors (
                Id INTEGER NOT NULL CONSTRAINT PK_Vendors PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                ContactEmail TEXT NULL,
                ContactPhone TEXT NULL,
                Notes TEXT NULL,
                IsPreferred INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await EnsureTableColumnAsync(connection, "MaintenanceRecords", "Status", "INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "MaintenanceRecords", "VendorName", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "MaintenanceRecords", "TicketNumber", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "MaintenanceRecords", "Diagnosis", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "MaintenanceRecords", "ReceivedAt", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "MaintenanceRecords", "ReturnedAt", "TEXT NULL").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS CostCenters (
                Id INTEGER NOT NULL CONSTRAINT PK_CostCenters PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                AnnualBudget TEXT NOT NULL DEFAULT '0',
                Notes TEXT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE UNIQUE INDEX IF NOT EXISTS IX_CostCenters_CompanyId_Code
            ON CostCenters (CompanyId, Code);
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS BudgetRequests (
                Id INTEGER NOT NULL CONSTRAINT PK_BudgetRequests PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                VendorId INTEGER NULL,
                SecondaryVendorId INTEGER NULL,
                CostCenterAccountId INTEGER NULL,
                Title TEXT NOT NULL,
                RequestedBy TEXT NOT NULL,
                Description TEXT NULL,
                RequestedAt TEXT NOT NULL,
                NeededBy TEXT NULL,
                Status INTEGER NOT NULL,
                CurrencyCode TEXT NOT NULL,
                EstimatedTotal TEXT NOT NULL DEFAULT '0',
                ApprovedTotal TEXT NULL,
                Notes TEXT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE,
                FOREIGN KEY (VendorId) REFERENCES Vendors (Id) ON DELETE SET NULL,
                FOREIGN KEY (SecondaryVendorId) REFERENCES Vendors (Id) ON DELETE SET NULL,
                FOREIGN KEY (CostCenterAccountId) REFERENCES CostCenters (Id) ON DELETE SET NULL
            );
            """).ConfigureAwait(false);

        await EnsureTableColumnAsync(connection, "BudgetRequests", "SecondaryVendorId", "INTEGER NULL").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS BudgetRequestItems (
                Id INTEGER NOT NULL CONSTRAINT PK_BudgetRequestItems PRIMARY KEY AUTOINCREMENT,
                BudgetRequestId INTEGER NOT NULL,
                ItemType INTEGER NOT NULL,
                Description TEXT NOT NULL,
                Quantity TEXT NOT NULL DEFAULT '1',
                UnitPrice TEXT NOT NULL DEFAULT '0',
                Notes TEXT NULL,
                FOREIGN KEY (BudgetRequestId) REFERENCES BudgetRequests (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS ContractRenewals (
                Id INTEGER NOT NULL CONSTRAINT PK_ContractRenewals PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                AssetId INTEGER NULL,
                Kind INTEGER NOT NULL,
                Name TEXT NOT NULL,
                VendorName TEXT NULL,
                ReferenceCode TEXT NULL,
                StartDate TEXT NULL,
                EndDate TEXT NOT NULL,
                AlertDays INTEGER NOT NULL DEFAULT 30,
                AnnualCost TEXT NULL,
                Notes TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE,
                FOREIGN KEY (AssetId) REFERENCES Assets (Id) ON DELETE SET NULL
            );
            """).ConfigureAwait(false);

        await EnsureTableColumnAsync(connection, "ContractRenewals", "AssetId", "INTEGER NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "Kind", "INTEGER NOT NULL DEFAULT 5").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "VendorName", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "ReferenceCode", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "StartDate", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "EndDate", "TEXT NOT NULL DEFAULT '2026-12-31'").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "AlertDays", "INTEGER NOT NULL DEFAULT 30").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "AnnualCost", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "Notes", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "ContractRenewals", "IsActive", "INTEGER NOT NULL DEFAULT 1").ConfigureAwait(false);

        await ExecuteNonQueryAsync(connection, """
            CREATE TABLE IF NOT EXISTS EmployeeOffboardings (
                Id INTEGER NOT NULL CONSTRAINT PK_EmployeeOffboardings PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL,
                EmployeeId INTEGER NOT NULL,
                PlannedExitDate TEXT NOT NULL,
                InitiatedAt TEXT NOT NULL,
                CompletedAt TEXT NULL,
                ReturnedLaptop INTEGER NOT NULL DEFAULT 0,
                ReturnedPhone INTEGER NOT NULL DEFAULT 0,
                RecoveredOtherAssets INTEGER NOT NULL DEFAULT 0,
                ClosedAccounts INTEGER NOT NULL DEFAULT 0,
                ReleasedLicenses INTEGER NOT NULL DEFAULT 0,
                AssignedAssetsSummary TEXT NULL,
                ReleasedLicensesSummary TEXT NULL,
                Notes TEXT NULL,
                FOREIGN KEY (CompanyId) REFERENCES Companies (Id) ON DELETE CASCADE,
                FOREIGN KEY (EmployeeId) REFERENCES Employees (Id) ON DELETE CASCADE
            );
            """).ConfigureAwait(false);

        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "PlannedExitDate", "TEXT NOT NULL DEFAULT '2026-12-31'").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "InitiatedAt", "TEXT NOT NULL DEFAULT '2026-01-01T00:00:00Z'").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "CompletedAt", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "ReturnedLaptop", "INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "ReturnedPhone", "INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "RecoveredOtherAssets", "INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "ClosedAccounts", "INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "ReleasedLicenses", "INTEGER NOT NULL DEFAULT 0").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "AssignedAssetsSummary", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "ReleasedLicensesSummary", "TEXT NULL").ConfigureAwait(false);
        await EnsureTableColumnAsync(connection, "EmployeeOffboardings", "Notes", "TEXT NULL").ConfigureAwait(false);
    }

    private static async Task EnsureSiteSeedDataAsync(AppDbContext context)
    {
        var companies = await context.Companies
            .Include(c => c.Assets)
            .ToListAsync()
            .ConfigureAwait(false);

        foreach (var company in companies)
        {
            var existingSites = await context.Sites
                .Where(s => s.CompanyId == company.Id)
                .ToListAsync()
                .ConfigureAwait(false);

            if (existingSites.Count == 0)
            {
                var siteNames = company.Assets
                    .Select(a => a.Location?.Trim())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(12)
                    .ToList();

                if (siteNames.Count == 0)
                {
                    context.Sites.Add(new Site
                    {
                        CompanyId = company.Id,
                        Name = "Casa matriz",
                        Code = "HQ",
                        IsActive = true
                    });
                }
                else
                {
                    for (var index = 0; index < siteNames.Count; index++)
                    {
                        context.Sites.Add(new Site
                        {
                            CompanyId = company.Id,
                            Name = siteNames[index]!,
                            Code = $"SED-{index + 1:D2}",
                            IsActive = true
                        });
                    }
                }

                await context.SaveChangesAsync().ConfigureAwait(false);

                existingSites = await context.Sites
                    .Where(s => s.CompanyId == company.Id)
                    .ToListAsync()
                    .ConfigureAwait(false);
            }

            foreach (var asset in company.Assets.Where(a => !a.SiteId.HasValue && !string.IsNullOrWhiteSpace(a.Location)))
            {
                var site = existingSites.FirstOrDefault(s =>
                    string.Equals(s.Name, asset.Location!.Trim(), StringComparison.OrdinalIgnoreCase));

                if (site != null)
                {
                    asset.SiteId = site.Id;
                }
            }
        }

        await context.SaveChangesAsync().ConfigureAwait(false);
    }

    private static async Task EnsureBudgetSeedDataAsync(AppDbContext context)
    {
        var companies = await context.Companies.AsNoTracking().ToListAsync().ConfigureAwait(false);

        foreach (var company in companies)
        {
            if (!await context.Vendors.AnyAsync(v => v.CompanyId == company.Id).ConfigureAwait(false))
            {
                context.Vendors.AddRange(
                    new Vendor
                    {
                        CompanyId = company.Id,
                        Name = "Microsoft Partner",
                        ContactEmail = "ventas@mspartner.local",
                        IsPreferred = true,
                        Notes = "Licenciamiento Microsoft y productividad"
                    },
                    new Vendor
                    {
                        CompanyId = company.Id,
                        Name = "Proveedor Mineria TI",
                        ContactEmail = "cotizaciones@proveedormineria.local",
                        Notes = "Equipamiento terreno y perifericos"
                    });
            }

            if (!await context.CostCenters.AnyAsync(c => c.CompanyId == company.Id).ConfigureAwait(false))
            {
                context.CostCenters.AddRange(
                    new CostCenterAccount
                    {
                        CompanyId = company.Id,
                        Code = "TI-OPEX",
                        Name = "Operacion TI - servicios y gastos recurrentes",
                        AnnualBudget = 32000000m,
                        Notes = "Internet, licencias, soporte, renovaciones y servicios mensuales"
                    },
                    new CostCenterAccount
                    {
                        CompanyId = company.Id,
                        Code = "TI-CAPEX",
                        Name = "Inversion TI - compras e implementaciones",
                        AnnualBudget = 46000000m,
                        Notes = "Equipamiento, implementaciones, proyectos y compras mayores"
                    });
            }
            else
            {
                var existingCostCenters = await context.CostCenters.Where(c => c.CompanyId == company.Id).ToListAsync().ConfigureAwait(false);
                foreach (var costCenter in existingCostCenters)
                {
                    if (string.Equals(costCenter.Code, "TI-OPEX", StringComparison.OrdinalIgnoreCase))
                    {
                        costCenter.Name = "Operacion TI - servicios y gastos recurrentes";
                        costCenter.Notes = "Internet, licencias, soporte, renovaciones y servicios mensuales";
                    }
                    else if (string.Equals(costCenter.Code, "TI-CAPEX", StringComparison.OrdinalIgnoreCase))
                    {
                        costCenter.Name = "Inversion TI - compras e implementaciones";
                        costCenter.Notes = "Equipamiento, implementaciones, proyectos y compras mayores";
                    }
                }
            }
        }

        await context.SaveChangesAsync().ConfigureAwait(false);

        foreach (var company in companies)
        {
            if (await context.BudgetRequests.AnyAsync(b => b.CompanyId == company.Id).ConfigureAwait(false))
            {
                continue;
            }

            var vendor = await context.Vendors.FirstAsync(v => v.CompanyId == company.Id).ConfigureAwait(false);
            var costCenter = await context.CostCenters.FirstAsync(c => c.CompanyId == company.Id).ConfigureAwait(false);

            context.BudgetRequests.Add(new BudgetRequest
            {
                CompanyId = company.Id,
                VendorId = vendor.Id,
                CostCenterAccountId = costCenter.Id,
                Title = "Renovacion Microsoft 365 y expansion de licencias",
                RequestedBy = "Area TI",
                Description = "Cobertura de licencias para correo, ofimatica y colaboracion del nuevo personal.",
                RequestedAt = DateTime.UtcNow.AddDays(-3),
                NeededBy = DateTime.Today.AddDays(12),
                Status = BudgetRequestStatus.Requested,
                CurrencyCode = "CLP",
                EstimatedTotal = 3620000m,
                Notes = "Prioridad alta por crecimiento de dotacion.",
                Items = new List<BudgetRequestItem>
                {
                    new()
                    {
                        ItemType = BudgetItemType.License,
                        Description = "Microsoft 365 Business Premium - 15 usuarios",
                        Quantity = 15,
                        UnitPrice = 198000m
                    },
                    new()
                    {
                        ItemType = BudgetItemType.Service,
                        Description = "Implementacion y configuracion inicial",
                        Quantity = 1,
                        UnitPrice = 650000m
                    }
                }
            });
        }

        await context.SaveChangesAsync().ConfigureAwait(false);
    }

    private static async Task EnsureOperationsSeedDataAsync(AppDbContext context)
    {
        var companies = await context.Companies
            .Include(c => c.Employees)
            .Include(c => c.Assets)
            .Include(c => c.SoftwareLicenses)
            .ToListAsync()
            .ConfigureAwait(false);

        foreach (var company in companies)
        {
            if (!await context.SoftwareLicenseAssignments.AnyAsync(a => a.CompanyId == company.Id).ConfigureAwait(false))
            {
                var primaryLicense = company.SoftwareLicenses.FirstOrDefault();
                if (primaryLicense != null)
                {
                    context.SoftwareLicenseAssignments.Add(new SoftwareLicenseAssignment
                    {
                        CompanyId = company.Id,
                        SoftwareLicenseId = primaryLicense.Id,
                        EmployeeId = company.Employees.FirstOrDefault()?.Id,
                        AssetId = company.Assets.FirstOrDefault()?.Id,
                        AssignedToName = company.Employees.FirstOrDefault()?.FullName
                            ?? company.Assets.FirstOrDefault()?.DisplayLabel
                            ?? "Operador TI",
                        Quantity = 1,
                        AssignedAt = DateTime.UtcNow.AddDays(-10),
                        Notes = "Asignacion inicial de ejemplo",
                        IsActive = true
                    });
                }
            }

            if (!await context.ContractRenewals.AnyAsync(r => r.CompanyId == company.Id).ConfigureAwait(false))
            {
                var firstAsset = company.Assets.FirstOrDefault();
                context.ContractRenewals.AddRange(
                    new ContractRenewal
                    {
                        CompanyId = company.Id,
                        AssetId = firstAsset?.Id,
                        Kind = RenewalKind.Warranty,
                        Name = "Garantia extendida notebook principal",
                        VendorName = "HP / Partner local",
                        ReferenceCode = "GAR-HP-2026-01",
                        StartDate = DateTime.Today.AddMonths(-8),
                        EndDate = DateTime.Today.AddDays(25),
                        AlertDays = 30,
                        AnnualCost = 180000m,
                        Notes = "Cobertura de hardware y bateria",
                        IsActive = true
                    },
                    new ContractRenewal
                    {
                        CompanyId = company.Id,
                        Kind = RenewalKind.Domain,
                        Name = "Dominio corporativo principal",
                        VendorName = "NIC / Registrador",
                        ReferenceCode = "DOM-CORP-01",
                        StartDate = DateTime.Today.AddMonths(-11),
                        EndDate = DateTime.Today.AddDays(48),
                        AlertDays = 45,
                        AnnualCost = 22000m,
                        Notes = "Renovacion dominio publico principal",
                        IsActive = true
                    },
                    new ContractRenewal
                    {
                        CompanyId = company.Id,
                        AssetId = company.Assets.FirstOrDefault(a => a.Category == AssetCategory.NetworkDevice)?.Id,
                        Kind = RenewalKind.SupportSla,
                        Name = "SLA switch core",
                        VendorName = "Cisco Partner",
                        ReferenceCode = "SLA-NET-CORE",
                        StartDate = DateTime.Today.AddMonths(-10),
                        EndDate = DateTime.Today.AddDays(60),
                        AlertDays = 30,
                        AnnualCost = 650000m,
                        Notes = "Soporte avanzado con reemplazo",
                        IsActive = true
                    });
            }

            if (!await context.AuditLogEntries.AnyAsync(a => a.CompanyId == company.Id).ConfigureAwait(false))
            {
                context.AuditLogEntries.AddRange(
                    new AuditLogEntry
                    {
                        CompanyId = company.Id,
                        EntityType = "Sistema",
                        Action = "Inicializar",
                        Summary = "Se preparo la base operativa de TI.",
                        Detail = "Empresa, areas, activos, presupuestos y licencias quedaron listos para operar.",
                        Severity = "Info",
                        Actor = "Sistema",
                        OccurredAt = DateTime.UtcNow.AddDays(-14)
                    },
                    new AuditLogEntry
                    {
                        CompanyId = company.Id,
                        EntityType = "Control",
                        Action = "Seguimiento",
                        Summary = "Se recomienda completar responsables y centros de costo faltantes.",
                        Detail = "La herramienta ya detecta vacios de control para seguimiento ejecutivo.",
                        Severity = "Media",
                        Actor = "Sistema",
                        OccurredAt = DateTime.UtcNow.AddDays(-2)
                    });
            }
        }

        await context.SaveChangesAsync().ConfigureAwait(false);
    }

    private static async Task EnsureAssetColumnAsync(DbConnection connection, string columnName, string columnDefinition)
    {
        if (await ColumnExistsAsync(connection, "Assets", columnName).ConfigureAwait(false))
        {
            return;
        }

        await ExecuteNonQueryAsync(connection, $"ALTER TABLE Assets ADD COLUMN {columnName} {columnDefinition};").ConfigureAwait(false);
    }

    private static async Task EnsureTableColumnAsync(DbConnection connection, string tableName, string columnName, string columnDefinition)
    {
        if (await ColumnExistsAsync(connection, tableName, columnName).ConfigureAwait(false))
        {
            return;
        }

        await ExecuteNonQueryAsync(connection, $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnDefinition};").ConfigureAwait(false);
    }

    private static async Task<bool> ColumnExistsAsync(DbConnection connection, string tableName, string columnName)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info({tableName});";
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);

        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            if (string.Equals(reader["name"]?.ToString(), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task ExecuteNonQueryAsync(DbConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }
}
