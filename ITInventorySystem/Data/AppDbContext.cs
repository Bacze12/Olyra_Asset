using System.IO;
using ITInventorySystem.Models;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Data;

public class AppDbContext : DbContext
{
    public required DbSet<Company> Companies { get; set; }
    public required DbSet<Site> Sites { get; set; }
    public required DbSet<Department> Departments { get; set; }
    public required DbSet<Employee> Employees { get; set; }
    public required DbSet<Asset> Assets { get; set; }
    public required DbSet<MaintenanceRecord> MaintenanceRecords { get; set; }
    public required DbSet<AssetCategoryRule> AssetCategoryRules { get; set; }
    public required DbSet<SoftwareLicense> SoftwareLicenses { get; set; }
    public required DbSet<SoftwareLicenseAssignment> SoftwareLicenseAssignments { get; set; }
    public required DbSet<AccessAccount> AccessAccounts { get; set; }
    public required DbSet<AssetAssignment> AssetAssignments { get; set; }
    public required DbSet<AssetDocument> AssetDocuments { get; set; }
    public required DbSet<ContractRenewal> ContractRenewals { get; set; }
    public required DbSet<EmployeeOffboarding> EmployeeOffboardings { get; set; }
    public required DbSet<AuditLogEntry> AuditLogEntries { get; set; }
    public required DbSet<Vendor> Vendors { get; set; }
    public required DbSet<CostCenterAccount> CostCenters { get; set; }
    public required DbSet<BudgetRequest> BudgetRequests { get; set; }
    public required DbSet<BudgetRequestItem> BudgetRequestItems { get; set; }

    private readonly string _dbPath;

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ITInventorySystem");
        _dbPath = Path.Combine(appDataPath, "itinventory.db");

        if (!Directory.Exists(appDataPath))
        {
            Directory.CreateDirectory(appDataPath);
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={_dbPath}");
        }
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Company configuration
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.ContactName).HasMaxLength(255);
            entity.Property(e => e.ContactEmail).HasMaxLength(255);
            entity.Property(e => e.ContactPhone).HasMaxLength(20);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
        });

        // Department configuration
        modelBuilder.Entity<Site>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Code).HasMaxLength(60);
            entity.Property(e => e.IsActive).IsRequired();
            entity.HasOne(e => e.Company)
                .WithMany(c => c.Sites)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.CompanyId, e.Name }).IsUnique();
        });

        // Department configuration
        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.HasOne(d => d.Company)
                .WithMany(c => c.Departments)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.CompanyId, e.Name }).IsUnique();
        });

        // Employee configuration
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Position).HasMaxLength(255);
            entity.Property(e => e.IsActive).IsRequired();
            entity.HasOne(e => e.Company)
                .WithMany(c => c.Employees)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Asset configuration
        modelBuilder.Entity<Asset>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.InternalCode).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Brand).HasMaxLength(255);
            entity.Property(e => e.Model).HasMaxLength(255);
            entity.Property(e => e.VendorName).HasMaxLength(255);
            entity.Property(e => e.SerialNumber).HasMaxLength(255);
            entity.Property(e => e.Specifications).HasMaxLength(4000);
            entity.Property(e => e.Category).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.Property(e => e.CostCenter).HasMaxLength(120);
            entity.Property(e => e.AcquisitionCost).HasColumnType("TEXT");
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.HasIndex(e => new { e.CompanyId, e.InternalCode }).IsUnique();
            entity.HasOne(a => a.Company)
                .WithMany(c => c.Assets)
                .HasForeignKey(a => a.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Site)
                .WithMany(s => s.Assets)
                .HasForeignKey(a => a.SiteId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(a => a.Department)
                .WithMany(d => d.Assets)
                .HasForeignKey(a => a.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(a => a.AssignedEmployee)
                .WithMany(e => e.Assets)
                .HasForeignKey(a => a.AssignedEmployeeId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // MaintenanceRecord configuration
        modelBuilder.Entity<MaintenanceRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.PerformedBy).IsRequired().HasMaxLength(255);
            entity.Property(e => e.VendorName).HasMaxLength(255);
            entity.Property(e => e.TicketNumber).HasMaxLength(120);
            entity.Property(e => e.Diagnosis).HasMaxLength(2000);
            entity.Property(e => e.PerformedAt).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.HasOne(m => m.Asset)
                .WithMany(a => a.MaintenanceRecords)
                .HasForeignKey(m => m.AssetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AssetCategoryRule>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Prefix).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => new { e.CompanyId, e.Category }).IsUnique();
            entity.HasOne(e => e.Company)
                .WithMany(c => c.CategoryRules)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SoftwareLicense>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Vendor).IsRequired().HasMaxLength(255);
            entity.Property(e => e.LicenseKey).HasMaxLength(255);
            entity.Property(e => e.CostCenter).HasMaxLength(120);
            entity.Property(e => e.CostPerCycle).HasColumnType("TEXT");
            entity.Property(e => e.AnnualCost).HasColumnType("TEXT");
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.HasOne(e => e.Company)
                .WithMany(c => c.SoftwareLicenses)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SoftwareLicenseAssignment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssignedToName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.Quantity).IsRequired();
            entity.Property(e => e.AssignedAt).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.ReleasedReason).HasMaxLength(1000);
            entity.HasOne(e => e.Company)
                .WithMany(c => c.SoftwareLicenseAssignments)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.SoftwareLicense)
                .WithMany(l => l.Assignments)
                .HasForeignKey(e => e.SoftwareLicenseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Employee)
                .WithMany()
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Asset)
                .WithMany(a => a.SoftwareLicenseAssignments)
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AccessAccount>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DisplayName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.AccountIdentifier).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.HasOne(e => e.Company)
                .WithMany(c => c.AccessAccounts)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Employee)
                .WithMany(c => c.AccessAccounts)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Asset)
                .WithMany(a => a.AccessAccounts)
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Department)
                .WithMany()
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.SoftwareLicense)
                .WithMany(l => l.AccessAccounts)
                .HasForeignKey(e => e.SoftwareLicenseId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AssetAssignment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssignedToName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.LocationAtAssignment).HasMaxLength(500);
            entity.Property(e => e.DeliveryDocumentPath).HasMaxLength(1000);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.HasOne(e => e.Asset)
                .WithMany(a => a.AssignmentHistory)
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Company)
                .WithMany(c => c.AssetAssignments)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Employee)
                .WithMany()
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.Department)
                .WithMany()
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AssetDocument>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FilePath).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.HasOne(e => e.Asset)
                .WithMany(a => a.Documents)
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Company)
                .WithMany(c => c.AssetDocuments)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.MaintenanceRecord)
                .WithMany()
                .HasForeignKey(e => e.MaintenanceRecordId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ContractRenewal>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.VendorName).HasMaxLength(255);
            entity.Property(e => e.ReferenceCode).HasMaxLength(120);
            entity.Property(e => e.AnnualCost).HasColumnType("TEXT");
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.IsActive).IsRequired();
            entity.HasOne(e => e.Company)
                .WithMany(c => c.ContractRenewals)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Asset)
                .WithMany()
                .HasForeignKey(e => e.AssetId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<EmployeeOffboarding>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssignedAssetsSummary).HasMaxLength(2000);
            entity.Property(e => e.ReleasedLicensesSummary).HasMaxLength(2000);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.HasOne(e => e.Company)
                .WithMany(c => c.EmployeeOffboardings)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Employee)
                .WithMany(e => e.OffboardingHistory)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Vendor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.ContactEmail).HasMaxLength(255);
            entity.Property(e => e.ContactPhone).HasMaxLength(40);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.HasOne(e => e.Company)
                .WithMany(c => c.Vendors)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CostCenterAccount>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.AnnualBudget).HasColumnType("TEXT");
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.HasIndex(e => new { e.CompanyId, e.Code }).IsUnique();
            entity.HasOne(e => e.Company)
                .WithMany(c => c.CostCenters)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLogEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityType).IsRequired().HasMaxLength(120);
            entity.Property(e => e.Action).IsRequired().HasMaxLength(120);
            entity.Property(e => e.Summary).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Detail).HasMaxLength(2000);
            entity.Property(e => e.Area).IsRequired().HasMaxLength(120);
            entity.Property(e => e.Severity).IsRequired().HasMaxLength(40);
            entity.Property(e => e.Actor).IsRequired().HasMaxLength(120);
            entity.Property(e => e.OccurredAt).IsRequired();
            entity.HasOne(e => e.Company)
                .WithMany(c => c.AuditLogEntries)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.CompanyId, e.OccurredAt });
        });

        modelBuilder.Entity<BudgetRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(255);
            entity.Property(e => e.RequestedBy).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.CurrencyCode).IsRequired().HasMaxLength(10);
            entity.Property(e => e.EstimatedTotal).HasColumnType("TEXT");
            entity.Property(e => e.ApprovedTotal).HasColumnType("TEXT");
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.HasOne(e => e.Company)
                .WithMany(c => c.BudgetRequests)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Vendor)
                .WithMany(v => v.BudgetRequests)
                .HasForeignKey(e => e.VendorId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.SecondaryVendor)
                .WithMany(v => v.ReferencedBudgetRequests)
                .HasForeignKey(e => e.SecondaryVendorId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(e => e.CostCenterAccount)
                .WithMany(c => c.BudgetRequests)
                .HasForeignKey(e => e.CostCenterAccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<BudgetRequestItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Quantity).HasColumnType("TEXT");
            entity.Property(e => e.UnitPrice).HasColumnType("TEXT");
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.HasOne(e => e.BudgetRequest)
                .WithMany(b => b.Items)
                .HasForeignKey(e => e.BudgetRequestId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
