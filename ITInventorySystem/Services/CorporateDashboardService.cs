using ITInventorySystem.Data;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ITInventorySystem.Services;

public class CorporateDashboardService : ICorporateDashboardService
{
    private readonly AppDbContext _context;
    private readonly IAuditService _auditService;

    public CorporateDashboardService(AppDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<CorporateDashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var companies = await _context.Companies
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var assets = await _context.Assets
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var licenses = await _context.SoftwareLicenses
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var licenseAssignments = await _context.SoftwareLicenseAssignments
            .AsNoTracking()
            .Where(a => a.IsActive)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var budgetRequests = await _context.BudgetRequests
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var costCenters = await _context.CostCenters
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var documents = await _context.AssetDocuments
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var recentAudit = (await _auditService.GetRecentCorporateAsync(30, cancellationToken).ConfigureAwait(false)).ToList();

        var expiringLimit = DateTime.UtcNow.Date.AddDays(45);
        var approvedStatuses = new[]
        {
            BudgetRequestStatus.Approved,
            BudgetRequestStatus.Purchased
        };

        var companySummaries = companies.Select(company =>
        {
            var companyAssets = assets.Where(a => a.CompanyId == company.Id).ToList();
            var companyLicenses = licenses.Where(l => l.CompanyId == company.Id).ToList();
            var companyBudgets = budgetRequests.Where(b => b.CompanyId == company.Id).ToList();
            var companyCostCenters = costCenters.Where(c => c.CompanyId == company.Id).ToList();
            var companyDocuments = documents.Where(d => d.CompanyId == company.Id).ToList();
            var companyLicenseAssignments = licenseAssignments.Where(a => a.CompanyId == company.Id).ToList();

            var approvedSpend = companyBudgets
                .Where(b => approvedStatuses.Contains(b.Status))
                .Sum(b => b.ApprovedTotal ?? b.EstimatedTotal);

            var controlCoverage = CalculateCoverage(companyAssets, companyDocuments);
            var budgetCapacity = companyCostCenters.Sum(c => c.AnnualBudget);
            var budgetUsage = budgetCapacity > 0
                ? Math.Round((double)(approvedSpend / budgetCapacity * 100m), 1)
                : 0d;

            return new CorporateCompanyHealthSnapshot
            {
                CompanyId = company.Id,
                CompanyName = company.Name,
                CompanyCode = company.Code,
                TotalAssets = companyAssets.Count,
                ExpiringLicenses = companyLicenses.Count(l => l.RenewalDate.HasValue && l.RenewalDate.Value.Date <= expiringLimit),
                ExpiringWarranties = companyAssets.Count(a => a.WarrantyExpiration.HasValue && a.WarrantyExpiration.Value.Date <= expiringLimit),
                AssetsWithoutResponsible = companyAssets.Count(a => !a.AssignedEmployeeId.HasValue),
                AssetsWithoutCostCenter = companyAssets.Count(a => string.IsNullOrWhiteSpace(a.CostCenter)),
                AssetsWithoutDepartment = companyAssets.Count(a => !a.DepartmentId.HasValue),
                AssetsWithoutDocuments = companyAssets.Count(a => !companyDocuments.Any(d => d.AssetId == a.Id)),
                AnnualLicenseCost = companyLicenses.Sum(l => l.GetProjectedAnnualCost()),
                LicenseAssignmentsCount = companyLicenseAssignments.Sum(a => a.Quantity),
                ApprovedSpend = approvedSpend,
                BudgetCapacity = budgetCapacity,
                BudgetUsagePercentage = budgetUsage,
                ControlCoveragePercentage = controlCoverage
            };
        }).ToList();

        var costCenterSummaries = costCenters
            .Select(center =>
            {
                var approvedSpend = budgetRequests
                    .Where(b => b.CostCenterAccountId == center.Id && approvedStatuses.Contains(b.Status))
                    .Sum(b => b.ApprovedTotal ?? b.EstimatedTotal);

                var usage = center.AnnualBudget > 0
                    ? Math.Round((double)(approvedSpend / center.AnnualBudget * 100m), 1)
                    : 0d;

                var companyCode = companies.FirstOrDefault(c => c.Id == center.CompanyId)?.Code ?? string.Empty;

                return new CorporateCostCenterSummary
                {
                    CompanyCode = companyCode,
                    Code = center.Code,
                    Name = center.Name,
                    AnnualBudget = center.AnnualBudget,
                    ApprovedSpend = approvedSpend,
                    UsagePercentage = usage
                };
            })
            .OrderByDescending(c => c.UsagePercentage)
            .ThenByDescending(c => c.ApprovedSpend)
            .Take(8)
            .ToList();

        var alerts = BuildAlerts(companySummaries, costCenterSummaries);
        var readinessScore = CalculateExecutiveReadiness(
            assets.Count,
            companySummaries.Sum(c => c.AssetsWithoutResponsible),
            companySummaries.Sum(c => c.AssetsWithoutCostCenter),
            companySummaries.Sum(c => c.AssetsWithoutDepartment),
            companySummaries.Sum(c => c.AssetsWithoutDocuments),
            alerts.Count(a => string.Equals(a.Severity, "Alta", StringComparison.OrdinalIgnoreCase)));

        return new CorporateDashboardSummary
        {
            TotalCompanies = companies.Count,
            ActiveCompanies = companies.Count(c => c.IsActive),
            TotalAssets = assets.Count,
            AssetsWithoutResponsible = assets.Count(a => !a.AssignedEmployeeId.HasValue),
            AssetsWithoutCostCenter = assets.Count(a => string.IsNullOrWhiteSpace(a.CostCenter)),
            AssetsWithoutDepartment = assets.Count(a => !a.DepartmentId.HasValue),
            AssetsWithoutDocuments = assets.Count(a => !documents.Any(d => d.AssetId == a.Id)),
            WarrantiesExpiringSoon = assets.Count(a => a.WarrantyExpiration.HasValue && a.WarrantyExpiration.Value.Date <= expiringLimit),
            LicensesExpiringSoon = licenses.Count(l => l.RenewalDate.HasValue && l.RenewalDate.Value.Date <= expiringLimit),
            LicenseAssignmentsCount = licenseAssignments.Sum(a => a.Quantity),
            TotalAnnualLicenseCost = licenses.Sum(l => l.GetProjectedAnnualCost()),
            TotalApprovedSpend = budgetRequests
                .Where(b => approvedStatuses.Contains(b.Status))
                .Sum(b => b.ApprovedTotal ?? b.EstimatedTotal),
            TotalBudgetCapacity = costCenters.Sum(c => c.AnnualBudget),
            OpenBudgetRequests = budgetRequests.Count(b => b.Status == BudgetRequestStatus.Draft || b.Status == BudgetRequestStatus.Requested),
            CriticalAlertsCount = alerts.Count(a => string.Equals(a.Severity, "Alta", StringComparison.OrdinalIgnoreCase)),
            ExecutiveReadinessScore = readinessScore,
            ExecutiveStatus = GetExecutiveStatus(readinessScore),
            ControlCoveragePercentage = CalculateCoverage(assets, documents),
            Companies = companySummaries,
            CostCenters = costCenterSummaries,
            Alerts = alerts,
            RecentAuditEntries = recentAudit
        };
    }

    private static double CalculateCoverage(IEnumerable<Asset> assets, IEnumerable<AssetDocument>? documents = null)
    {
        var assetList = assets.ToList();
        if (assetList.Count == 0)
        {
            return 100d;
        }

        var documentAssetIds = documents?.Select(d => d.AssetId).ToHashSet() ?? [];

        var controlledAssets = assetList.Count(asset =>
            asset.AssignedEmployeeId.HasValue &&
            asset.DepartmentId.HasValue &&
            !string.IsNullOrWhiteSpace(asset.CostCenter) &&
            asset.AcquisitionCost.HasValue &&
            documentAssetIds.Contains(asset.Id));

        return Math.Round(controlledAssets * 100d / assetList.Count, 1);
    }

    private static List<CorporateAlert> BuildAlerts(
        IEnumerable<CorporateCompanyHealthSnapshot> companies,
        IEnumerable<CorporateCostCenterSummary> costCenters)
    {
        var alerts = new List<CorporateAlert>();

        foreach (var company in companies)
        {
            if (company.ExpiringLicenses > 0)
            {
                alerts.Add(new CorporateAlert
                {
                    Title = $"Licencias por renovar en {company.CompanyName}",
                    Detail = $"{company.ExpiringLicenses} licencia(s) vencen en los proximos 45 dias.",
                    Severity = "Alta",
                    Color = "#FFE74C3C"
                });
            }

            if (company.AssetsWithoutResponsible > 0)
            {
                alerts.Add(new CorporateAlert
                {
                    Title = $"Activos sin responsable en {company.CompanyName}",
                    Detail = $"{company.AssetsWithoutResponsible} activo(s) siguen sin responsable asignado.",
                    Severity = "Alta",
                    Color = "#FFF39C12"
                });
            }

            if (company.AssetsWithoutDocuments > 0)
            {
                alerts.Add(new CorporateAlert
                {
                    Title = $"Activos sin respaldo documental en {company.CompanyName}",
                    Detail = $"{company.AssetsWithoutDocuments} activo(s) no tienen acta, garantia o evidencia asociada.",
                    Severity = "Alta",
                    Color = "#FFE74C3C"
                });
            }

            if (company.BudgetUsagePercentage >= 90)
            {
                alerts.Add(new CorporateAlert
                {
                    Title = $"Presupuesto tensionado en {company.CompanyName}",
                    Detail = $"El consumo aprobado ya va en {company.BudgetUsagePercentage:N1}% de su capacidad anual.",
                    Severity = "Media",
                    Color = "#FFF39C12"
                });
            }

            if (company.ControlCoveragePercentage < 80 && company.TotalAssets > 0)
            {
                alerts.Add(new CorporateAlert
                {
                    Title = $"Cobertura operativa baja en {company.CompanyName}",
                    Detail = $"Solo {company.ControlCoveragePercentage:N1}% de los activos tiene control completo.",
                    Severity = "Media",
                    Color = "#FF4F8EF7"
                });
            }

            if (company.LicenseAssignmentsCount == 0 && company.AnnualLicenseCost > 0)
            {
                alerts.Add(new CorporateAlert
                {
                    Title = $"Licencias sin trazabilidad en {company.CompanyName}",
                    Detail = "Hay costo recurrente en licencias, pero aun no hay asignaciones nominales registradas.",
                    Severity = "Media",
                    Color = "#FF4F8EF7"
                });
            }
        }

        foreach (var costCenter in costCenters.Where(c => c.UsagePercentage >= 95))
        {
            alerts.Add(new CorporateAlert
            {
                Title = $"Centro de costo al limite: {costCenter.Code}",
                Detail = $"{costCenter.CompanyCode} usa {costCenter.UsagePercentage:N1}% del presupuesto anual en {costCenter.Name}.",
                Severity = "Alta",
                Color = "#FFE74C3C"
            });
        }

        return alerts
            .OrderByDescending(a => a.Severity == "Alta")
            .ThenBy(a => a.Title)
            .Take(10)
            .ToList();
    }

    private static double CalculateExecutiveReadiness(
        int totalAssets,
        int withoutResponsible,
        int withoutCostCenter,
        int withoutDepartment,
        int withoutDocuments,
        int criticalAlerts)
    {
        if (totalAssets == 0)
        {
            return 100d;
        }

        var gapWeight = withoutResponsible + withoutCostCenter + withoutDepartment + withoutDocuments;
        var gapPenalty = Math.Min(75d, gapWeight * 100d / (totalAssets * 4d));
        var alertPenalty = Math.Min(25d, criticalAlerts * 6d);
        return Math.Round(Math.Max(0d, 100d - gapPenalty - alertPenalty), 1);
    }

    private static string GetExecutiveStatus(double readinessScore)
    {
        if (readinessScore >= 90d)
        {
            return "Bajo control";
        }

        if (readinessScore >= 75d)
        {
            return "Atencion gestionada";
        }

        return "Riesgo operativo";
    }
}
