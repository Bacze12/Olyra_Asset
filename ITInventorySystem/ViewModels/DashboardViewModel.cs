using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Helpers;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly IAssetService _assetService;
    private readonly IBudgetService _budgetService;
    private readonly IOperationsService _operationsService;
    private readonly IDialogService _dialogService;
    private readonly ICompanyService _companyService;
    private readonly IFileLauncherService _fileLauncherService;
    private int _currentCompanyId;
    private string _currentCompanyName = "Empresa activa";

    [ObservableProperty] private int totalAssets;
    [ObservableProperty] private int activeAssets;
    [ObservableProperty] private int availableAssets;
    [ObservableProperty] private int damagedAssets;
    [ObservableProperty] private int underMaintenanceAssets;
    [ObservableProperty] private int retiredAssets;
    [ObservableProperty] private int warrantyExpiringSoon;
    [ObservableProperty] private int licensesExpiringSoon;
    [ObservableProperty] private int assignedAssets;
    [ObservableProperty] private int attachedDocuments;
    [ObservableProperty] private decimal totalLicenseCost;
    [ObservableProperty] private decimal requestedBudgetTotal;
    [ObservableProperty] private decimal approvedBudgetTotal;
    [ObservableProperty] private decimal totalBudgetCapacity;
    [ObservableProperty] private int openBudgetRequests;
    [ObservableProperty] private int assetsWithoutResponsible;
    [ObservableProperty] private int assetsWithoutCostCenter;
    [ObservableProperty] private int assetsWithoutDepartment;
    [ObservableProperty] private int assetsWithoutPurchaseCost;
    [ObservableProperty] private int assetsWithoutDocuments;
    [ObservableProperty] private int lowAvailabilityLicenses;
    [ObservableProperty] private int licensesWithoutTraceability;
    [ObservableProperty] private int criticalAuditEvents;
    [ObservableProperty] private int totalAssignedLicenseSeats;
    [ObservableProperty] private double assetControlCoverage;
    [ObservableProperty] private double budgetUsagePercentage;
    [ObservableProperty] private ObservableCollection<BarMetricItem> assetsByCategory = [];
    [ObservableProperty] private ObservableCollection<BarMetricItem> assetsByDepartment = [];
    [ObservableProperty] private ObservableCollection<BarMetricItem> assetsBySite = [];
    [ObservableProperty] private ObservableCollection<BarMetricItem> assetsByCostCenter = [];
    [ObservableProperty] private ObservableCollection<AlertFeedItem> alertFeed = [];
    [ObservableProperty] private ObservableCollection<FollowUpAlertItem> followUpAlerts = [];
    [ObservableProperty] private ObservableCollection<MonthlyPerformanceItem> monthlyPerformance = [];
    [ObservableProperty] private ObservableCollection<OperationalMilestoneItem> upcomingMilestones = [];
    [ObservableProperty] private ObservableCollection<CollaboratorGapItem> collaboratorGaps = [];
    [ObservableProperty] private ObservableCollection<AreaGapSummaryItem> areaGapSummary = [];
    [ObservableProperty] private ObservableCollection<Asset> recentAssets = [];
    [ObservableProperty] private ObservableCollection<AreaHealthItem> areaHealth = [];
    [ObservableProperty] private ObservableCollection<ExecutiveSummaryItem> executiveSummary = [];
    [ObservableProperty] private int criticalAlertsCount;
    [ObservableProperty] private int controlledAreasCount;
    [ObservableProperty] private double executiveReadinessScore;
    [ObservableProperty] private int followUpsDueThisWeek;
    [ObservableProperty] private int followUpsDueThisMonth;
    [ObservableProperty] private int collaboratorsWithGaps;
    [ObservableProperty] private int collaboratorsMissingAssets;
    [ObservableProperty] private int collaboratorsMissingLicenses;
    [ObservableProperty] private int collaboratorsMissingDocuments;
    [ObservableProperty] private int collaboratorsMissingArea;
    [ObservableProperty] private int collaboratorsMissingEmail;
    [ObservableProperty] private string monthlyMomentumStatus = "Estable";
    [ObservableProperty] private string monthlyMomentumDetail = "Sin variacion relevante.";

    public decimal AvailableBudgetBalance => TotalBudgetCapacity - ApprovedBudgetTotal;
    public bool HasAnnualBudgetCapacity => TotalBudgetCapacity > 0;
    public string AvailableBudgetBalanceLabel => HasAnnualBudgetCapacity ? $"CLP {AvailableBudgetBalance:N0}" : "Sin bolsa anual";
    public string BudgetCapacityLabel => HasAnnualBudgetCapacity ? $"CLP {TotalBudgetCapacity:N0}" : "No definida";
    public string BudgetOperatingMode => HasAnnualBudgetCapacity ? "Control con bolsa anual" : "Control por solicitudes";
    public string OperationalGapHardDataSummary =>
        $"Sin activos: {CollaboratorsMissingAssets} | sin licencias: {CollaboratorsMissingLicenses} | sin respaldo: {CollaboratorsMissingDocuments} | sin area: {CollaboratorsMissingArea} | sin correo: {CollaboratorsMissingEmail}";
    public string ExecutiveStatus =>
        CriticalAlertsCount > 0 ? "Atencion prioritaria" :
        ExecutiveReadinessScore >= 90 ? "Operacion controlada" :
        "Seguimiento requerido";

    public DashboardViewModel(
        IAssetService assetService,
        IBudgetService budgetService,
        IOperationsService operationsService,
        IDialogService dialogService,
        ICompanyService companyService,
        IFileLauncherService fileLauncherService)
    {
        _assetService = assetService;
        _budgetService = budgetService;
        _operationsService = operationsService;
        _dialogService = dialogService;
        _companyService = companyService;
        _fileLauncherService = fileLauncherService;
        Title = "Panel empresa activa";
    }

    public void SetCurrentCompany(int companyId)
    {
        _currentCompanyId = companyId;
    }

    [RelayCommand]
    public async Task LoadData()
    {
        try
        {
            IsBusy = true;
            var company = await _companyService.GetByIdAsync(_currentCompanyId).ConfigureAwait(false);
            _currentCompanyName = company?.Name ?? "Empresa activa";
            var stats = await _assetService.GetDashboardStatsAsync(_currentCompanyId).ConfigureAwait(false);
            var budgetRequests = (await _budgetService.GetBudgetRequestsAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var costCenters = (await _budgetService.GetCostCentersAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var assets = (await _assetService.GetByCompanyAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var licenses = (await _operationsService.GetSoftwareLicensesAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var licenseAssignments = (await _operationsService.GetSoftwareLicenseAssignmentsAsync(_currentCompanyId).ConfigureAwait(false)).Where(a => a.IsActive).ToList();
            var employees = (await _operationsService.GetCompanyEmployeesAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var accessAccounts = (await _operationsService.GetAccessAccountsAsync(_currentCompanyId).ConfigureAwait(false)).Where(item => item.IsEnabled).ToList();
            var auditEntries = (await _operationsService.GetRecentAuditEntriesAsync(_currentCompanyId).ConfigureAwait(false)).ToList();

            TotalAssets = stats.TotalAssets;
            ActiveAssets = stats.ActiveAssets;
            AvailableAssets = stats.AvailableAssets;
            DamagedAssets = stats.DamagedAssets;
            UnderMaintenanceAssets = stats.UnderMaintenanceAssets;
            RetiredAssets = stats.RetiredAssets;
            WarrantyExpiringSoon = stats.WarrantyExpiringSoon;
            LicensesExpiringSoon = stats.LicensesExpiringSoon;
            AssignedAssets = stats.AssignedAssets;
            AttachedDocuments = stats.AttachedDocuments;
            TotalLicenseCost = stats.TotalLicenseCost;
            RequestedBudgetTotal = budgetRequests.Sum(b => b.EstimatedTotal);
            ApprovedBudgetTotal = budgetRequests
                .Where(b => b.Status is BudgetRequestStatus.Approved or BudgetRequestStatus.Purchased)
                .Sum(b => b.ApprovedTotal ?? b.EstimatedTotal);
            TotalBudgetCapacity = costCenters.Sum(c => c.AnnualBudget);
            OpenBudgetRequests = budgetRequests.Count(b => b.Status is BudgetRequestStatus.Draft or BudgetRequestStatus.Requested);
            AssetsWithoutResponsible = assets.Count(a => !a.AssignedEmployeeId.HasValue);
            AssetsWithoutCostCenter = assets.Count(a => string.IsNullOrWhiteSpace(a.CostCenter));
            AssetsWithoutDepartment = assets.Count(a => !a.DepartmentId.HasValue);
            AssetsWithoutPurchaseCost = assets.Count(a => !a.AcquisitionCost.HasValue);
            AssetsWithoutDocuments = assets.Count(a => a.Documents.Count == 0);
            LowAvailabilityLicenses = licenses.Count(l => l.SeatsPurchased > 0 && l.AvailableSeats <= Math.Max(1, (int)Math.Ceiling(l.SeatsPurchased * 0.1)));
            LicensesWithoutTraceability = licenses.Count(l => licenseAssignments.Where(a => a.SoftwareLicenseId == l.Id).Sum(a => a.Quantity) < l.SeatsAssigned);
            CriticalAuditEvents = auditEntries.Count(a => string.Equals(a.Severity, "Alta", StringComparison.OrdinalIgnoreCase));
            TotalAssignedLicenseSeats = licenseAssignments.Sum(a => a.Quantity);
            AssetControlCoverage = CalculateCoverage(assets);
            BudgetUsagePercentage = TotalBudgetCapacity > 0
                ? Math.Round((double)(ApprovedBudgetTotal / TotalBudgetCapacity * 100m), 1)
                : 0d;
            OnPropertyChanged(nameof(AvailableBudgetBalance));
            OnPropertyChanged(nameof(HasAnnualBudgetCapacity));
            OnPropertyChanged(nameof(AvailableBudgetBalanceLabel));
            OnPropertyChanged(nameof(BudgetCapacityLabel));
            OnPropertyChanged(nameof(BudgetOperatingMode));

            AssetsByCategory = BuildCountBars(
                stats.AssetsByCategory
                    .OrderByDescending(c => c.Value)
                    .Select(c => (EnumHelper.GetDisplayName(c.Key), c.Value, GetCategoryColor(c.Key))));

            AssetsByDepartment = BuildCountBars(
                stats.AssetsByDepartment
                    .OrderByDescending(d => d.Value)
                    .Select(d => (d.Key, d.Value, "#FF4F8EF7")));

            AssetsBySite = BuildCountBars(
                stats.AssetsBySite
                    .OrderByDescending(s => s.Value)
                    .Take(6)
                    .Select(s => (s.Key, s.Value, s.Key == "Sin sede" ? "#FFE74C3C" : "#FF2ECC71")));

            AssetsByCostCenter = BuildCountBars(
                assets.GroupBy(a => string.IsNullOrWhiteSpace(a.CostCenter) ? "Sin centro" : a.CostCenter!.Trim())
                    .OrderByDescending(g => g.Count())
                    .Take(6)
                    .Select(g => (g.Key, g.Count(), g.Key == "Sin centro" ? "#FFE74C3C" : "#FF2ECC71")));

            AlertFeed = BuildAlerts();
            AreaHealth = BuildAreaHealth(assets);
            CollaboratorGaps = BuildCollaboratorGaps(employees, assets, licenseAssignments, accessAccounts);
            AreaGapSummary = BuildAreaGapSummary(CollaboratorGaps);
            FollowUpAlerts = BuildFollowUpAlerts(assets, licenses, budgetRequests);
            MonthlyPerformance = BuildMonthlyPerformance(assets, licenseAssignments, budgetRequests, auditEntries);
            UpcomingMilestones = BuildUpcomingMilestones(assets, licenses, budgetRequests);
            CriticalAlertsCount = AlertFeed.Count(a => string.Equals(a.Severity, "Alta", StringComparison.OrdinalIgnoreCase));
            ControlledAreasCount = AreaHealth.Count(a => a.HealthStatus == "Controlada");
            FollowUpsDueThisWeek = FollowUpAlerts.Count(a => a.DueLabel is "Hoy" or "48 horas" or "7 dias");
            FollowUpsDueThisMonth = FollowUpAlerts.Count;
            CollaboratorsWithGaps = CollaboratorGaps.Count(item => item.MissingCount > 0);
            CollaboratorsMissingAssets = CollaboratorGaps.Count(item => item.MissingAssets);
            CollaboratorsMissingLicenses = CollaboratorGaps.Count(item => item.MissingLicenses);
            CollaboratorsMissingDocuments = CollaboratorGaps.Count(item => item.MissingDocuments);
            CollaboratorsMissingArea = CollaboratorGaps.Count(item => item.MissingArea);
            CollaboratorsMissingEmail = CollaboratorGaps.Count(item => item.MissingEmail);
            OnPropertyChanged(nameof(OperationalGapHardDataSummary));
            (MonthlyMomentumStatus, MonthlyMomentumDetail) = BuildMonthlyMomentum(MonthlyPerformance);
            ExecutiveReadinessScore = CalculateExecutiveReadiness();
            ExecutiveSummary = BuildExecutiveSummary();
            OnPropertyChanged(nameof(ExecutiveStatus));

            RecentAssets = new ObservableCollection<Asset>(
                assets.OrderByDescending(a => a.CreatedAt).Take(5));

            StatusMessage = $"Panel cargado: {TotalAssets} activos en total";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al cargar el panel: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string GetCategoryColor(AssetCategory category)
    {
        return category switch
        {
            AssetCategory.PC => "#FF4F8EF7",
            AssetCategory.Laptop => "#FF2ECC71",
            AssetCategory.Printer => "#FFF39C12",
            AssetCategory.Monitor => "#FFE74C3C",
            AssetCategory.NetworkDevice => "#FF9B59B6",
            AssetCategory.Other => "#FF95A5A6",
            _ => "#FF4F8EF7"
        };
    }

    private static double CalculateCoverage(IReadOnlyCollection<Asset> assets)
    {
        if (assets.Count == 0)
        {
            return 100d;
        }

        var controlledAssets = assets.Count(asset =>
            asset.AssignedEmployeeId.HasValue &&
            asset.DepartmentId.HasValue &&
            !string.IsNullOrWhiteSpace(asset.CostCenter) &&
            asset.AcquisitionCost.HasValue);

        return Math.Round(controlledAssets * 100d / assets.Count, 1);
    }

    private static ObservableCollection<BarMetricItem> BuildCountBars(IEnumerable<(string label, int value, string color)> items)
    {
        var list = items.ToList();
        var maxValue = Math.Max(1, list.Select(item => item.value).DefaultIfEmpty(0).Max());

        return new ObservableCollection<BarMetricItem>(list.Select(item => new BarMetricItem
        {
            Label = item.label,
            ValueText = item.value.ToString(),
            Percentage = Math.Round(item.value * 100d / maxValue, 1),
            Color = item.color
        }));
    }

    private ObservableCollection<AlertFeedItem> BuildAlerts()
    {
        var alerts = new List<AlertFeedItem>();

        if (AssetsWithoutResponsible > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Activos sin responsable",
                Detail = $"{AssetsWithoutResponsible} activo(s) aun no tienen una persona asociada.",
                Severity = "Alta",
                Color = "#FFE74C3C"
            });
        }

        if (AssetsWithoutCostCenter > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Activos sin centro de costo",
                Detail = $"{AssetsWithoutCostCenter} activo(s) no imputan gasto a ninguna linea presupuestaria.",
                Severity = "Media",
                Color = "#FFF39C12"
            });
        }

        if (LicensesExpiringSoon > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Renovaciones de software proximas",
                Detail = $"{LicensesExpiringSoon} licencia(s) vencen dentro de los proximos 45 dias.",
                Severity = "Alta",
                Color = "#FFE74C3C"
            });
        }

        if (AssetsWithoutDocuments > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Activos sin respaldo documental",
                Detail = $"{AssetsWithoutDocuments} activo(s) no tienen acta, garantia o evidencia asociada.",
                Severity = "Alta",
                Color = "#FFE74C3C"
            });
        }

        if (LowAvailabilityLicenses > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Licencias con holgura baja",
                Detail = $"{LowAvailabilityLicenses} licencia(s) estan cerca de agotar sus asientos disponibles.",
                Severity = "Media",
                Color = "#FFF39C12"
            });
        }

        if (LicensesWithoutTraceability > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Licencias sin trazabilidad nominal",
                Detail = $"{LicensesWithoutTraceability} licencia(s) tienen uso declarado, pero no todas sus asignaciones estan identificadas por persona o equipo.",
                Severity = "Alta",
                Color = "#FFE74C3C"
            });
        }

        if (BudgetUsagePercentage >= 90)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Presupuesto muy exigido",
                Detail = $"El presupuesto aprobado ya consumio {BudgetUsagePercentage:N1}% de la capacidad anual.",
                Severity = "Media",
                Color = "#FFF39C12"
            });
        }

        if (OpenBudgetRequests > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Solicitudes presupuestarias abiertas",
                Detail = $"{OpenBudgetRequests} solicitud(es) siguen pendientes de resolucion o compra.",
                Severity = "Media",
                Color = "#FF4F8EF7"
            });
        }

        if (!HasAnnualBudgetCapacity && OpenBudgetRequests > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Operacion por solicitudes",
                Detail = "No hay una bolsa anual definida; el control financiero depende de aprobaciones caso a caso.",
                Severity = "Media",
                Color = "#FF4F8EF7"
            });
        }

        if (CriticalAuditEvents > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Eventos criticos recientes",
                Detail = $"{CriticalAuditEvents} evento(s) de bitacora quedaron marcados como de alto impacto.",
                Severity = "Alta",
                Color = "#FFE74C3C"
            });
        }

        if (AssetControlCoverage < 80 && TotalAssets > 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Cobertura de control incompleta",
                Detail = $"Solo {AssetControlCoverage:N1}% de los activos tiene responsable, area, centro de costo y costo de compra.",
                Severity = "Media",
                Color = "#FF4F8EF7"
            });
        }

        if (alerts.Count == 0)
        {
            alerts.Add(new AlertFeedItem
            {
                Title = "Control operativo en rango",
                Detail = "No hay alertas criticas inmediatas para la empresa activa.",
                Severity = "Controlado",
                Color = "#FF2ECC71"
            });
        }

        return new ObservableCollection<AlertFeedItem>(alerts);
    }

    [RelayCommand]
    public async Task ExportExecutiveReport()
    {
        try
        {
            var defaultName = $"informe-ejecutivo-{SanitizeFileName(_currentCompanyName)}-{DateTime.Now:yyyyMMdd}.html";
            var path = await _dialogService.ShowSaveFileDialogAsync("Archivo HTML (*.html)|*.html", defaultName).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                Directory.CreateDirectory(folder);
            }

            var html = BuildExecutiveReportHtml();
            await File.WriteAllTextAsync(path, html, Encoding.UTF8).ConfigureAwait(false);
            StatusMessage = $"Informe ejecutivo exportado: {Path.GetFileName(path)}";
            await _dialogService.ShowMessageAsync("Informe exportado", $"Se genero {Path.GetFileName(path)} en:\n{path}").ConfigureAwait(false);
            await _fileLauncherService.ShareAsync(path, "Compartir informe ejecutivo TI").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error al exportar", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task ExportOperationalGapsReport()
    {
        try
        {
            var defaultName = $"reporte-brechas-operativas-{SanitizeFileName(_currentCompanyName)}-{DateTime.Now:yyyyMMdd}.html";
            var path = await _dialogService.ShowSaveFileDialogAsync("Archivo HTML (*.html)|*.html", defaultName).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                Directory.CreateDirectory(folder);
            }

            var html = BuildOperationalGapsReportHtml();
            await File.WriteAllTextAsync(path, html, Encoding.UTF8).ConfigureAwait(false);
            StatusMessage = $"Reporte operativo exportado: {Path.GetFileName(path)}";
            await _dialogService.ShowMessageAsync("Reporte exportado", $"Se genero {Path.GetFileName(path)} en:\n{path}").ConfigureAwait(false);
            await _fileLauncherService.ShareAsync(path, "Compartir reporte de brechas TI").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error al exportar", ex.Message).ConfigureAwait(false);
        }
    }

    private ObservableCollection<AreaHealthItem> BuildAreaHealth(IEnumerable<Asset> assets)
    {
        var expiringLimit = DateTime.Today.AddDays(45);

        return new ObservableCollection<AreaHealthItem>(
            assets.GroupBy(a => a.Department?.Name ?? "Sin area")
                .OrderBy(g => g.Key)
                .Select(group =>
                {
                    var areaAssets = group.ToList();
                    var withoutResponsible = areaAssets.Count(a => !a.AssignedEmployeeId.HasValue);
                    var withoutCostCenter = areaAssets.Count(a => string.IsNullOrWhiteSpace(a.CostCenter));
                    var withoutPurchaseCost = areaAssets.Count(a => !a.AcquisitionCost.HasValue);
                    var expiringWarranties = areaAssets.Count(a => a.WarrantyExpiration.HasValue && a.WarrantyExpiration.Value.Date <= expiringLimit);
                    var coverage = CalculateCoverage(areaAssets);
                    var responsibilityCoverage = areaAssets.Count == 0 ? 100d : Math.Round(areaAssets.Count(a => a.AssignedEmployeeId.HasValue) * 100d / areaAssets.Count, 1);
                    var documentationCoverage = areaAssets.Count == 0 ? 100d : Math.Round(areaAssets.Count(a => a.Documents.Count > 0) * 100d / areaAssets.Count, 1);
                    var financialCoverage = areaAssets.Count == 0 ? 100d : Math.Round(areaAssets.Count(a => !string.IsNullOrWhiteSpace(a.CostCenter) && a.AcquisitionCost.HasValue) * 100d / areaAssets.Count, 1);
                    var openIssues = withoutResponsible + withoutCostCenter + withoutPurchaseCost + expiringWarranties;
                    var status = "Controlada";
                    var color = "#FF2ECC71";
                    var priorityAction = "Mantener seguimiento mensual y validar cambios nuevos.";
                    var nextReview = "30 dias";

                    if (coverage < 70 || (areaAssets.Count > 0 && withoutResponsible == areaAssets.Count))
                    {
                        status = "Critica";
                        color = "#FFE74C3C";
                        priorityAction = "Regularizar responsables, centros de costo y documentos faltantes hoy.";
                        nextReview = "48 horas";
                    }
                    else if (coverage < 85 || openIssues > 0)
                    {
                        status = "Atencion";
                        color = "#FFF39C12";
                        priorityAction = "Cerrar brechas operativas y revisar vencimientos de la semana.";
                        nextReview = "7 dias";
                    }

                    return new AreaHealthItem
                    {
                        AreaName = group.Key,
                        TotalAssets = areaAssets.Count,
                        AssetsWithoutResponsible = withoutResponsible,
                        AssetsWithoutCostCenter = withoutCostCenter,
                        AssetsWithoutPurchaseCost = withoutPurchaseCost,
                        ExpiringWarranties = expiringWarranties,
                        ControlCoveragePercentage = coverage,
                        OpenIssues = openIssues,
                        HealthStatus = status,
                        HealthColor = color,
                        Summary = BuildAreaSummary(areaAssets.Count, coverage, withoutResponsible, withoutCostCenter, expiringWarranties),
                        ResponsibilityCoveragePercentage = responsibilityCoverage,
                        DocumentationCoveragePercentage = documentationCoverage,
                        FinancialCoveragePercentage = financialCoverage,
                        PriorityAction = priorityAction,
                        SuggestedOwner = status == "Critica" ? "Jefe TI + Encargado area" : "Lider TI",
                        NextReviewLabel = nextReview
                    };
                }));
    }

    private ObservableCollection<ExecutiveSummaryItem> BuildExecutiveSummary()
    {
        return new ObservableCollection<ExecutiveSummaryItem>
        {
            new()
            {
                Label = "Estado ejecutivo",
                Value = ExecutiveStatus,
                Detail = $"Preparacion general del area: {ExecutiveReadinessScore:N1}%",
                Color = ExecutiveReadinessScore >= 90 ? "#FF2ECC71" : CriticalAlertsCount > 0 ? "#FFE74C3C" : "#FFF39C12"
            },
            new()
            {
                Label = "Riesgos criticos",
                Value = CriticalAlertsCount.ToString(),
                Detail = "Alertas altas que pueden golpear a jefatura si no se corrigen.",
                Color = CriticalAlertsCount == 0 ? "#FF2ECC71" : "#FFE74C3C"
            },
            new()
            {
                Label = "Areas controladas",
                Value = $"{ControlledAreasCount}/{Math.Max(1, AreaHealth.Count)}",
                Detail = "Areas con cobertura y trazabilidad en rango aceptable.",
                Color = ControlledAreasCount == AreaHealth.Count ? "#FF2ECC71" : "#FF4F8EF7"
            },
            new()
            {
                Label = "Activos disponibles",
                Value = AvailableAssets.ToString(),
                Detail = "Equipos activos sin asignacion directa a persona o area.",
                Color = AvailableAssets > 0 ? "#FF4F8EF7" : "#FF2ECC71"
            },
            new()
            {
                Label = "Trazabilidad de licencias",
                Value = $"{TotalAssignedLicenseSeats} asientos",
                Detail = LicensesWithoutTraceability == 0
                    ? "El uso de licencias queda respaldado nominalmente."
                    : $"{LicensesWithoutTraceability} licencia(s) aun tienen uso no trazado.",
                Color = LicensesWithoutTraceability == 0 ? "#FF2ECC71" : "#FFE74C3C"
            },
            new()
            {
                Label = "Seguimientos activos",
                Value = $"{FollowUpsDueThisWeek} esta semana",
                Detail = $"Total en bandeja: {FollowUpsDueThisMonth}.",
                Color = FollowUpsDueThisWeek == 0 ? "#FF2ECC71" : "#FFF39C12"
            },
            new()
            {
                Label = "Pulso mensual",
                Value = MonthlyMomentumStatus,
                Detail = MonthlyMomentumDetail,
                Color = MonthlyMomentumStatus == "Mejorando" ? "#FF2ECC71" : MonthlyMomentumStatus == "Atencion" ? "#FFE74C3C" : "#FF4F8EF7"
            },
            new()
            {
                Label = "Saldo disponible",
                Value = AvailableBudgetBalanceLabel,
                Detail = HasAnnualBudgetCapacity
                    ? $"Uso presupuestario actual: {BudgetUsagePercentage:N1}%"
                    : "Sin bolsa anual fija. Se trabaja por solicitudes y aprobaciones.",
                Color = HasAnnualBudgetCapacity
                    ? (BudgetUsagePercentage >= 90 ? "#FFF39C12" : "#FF2ECC71")
                    : "#FF4F8EF7"
            }
        };
    }

    private double CalculateExecutiveReadiness()
    {
        var baseScore = AssetControlCoverage;
        var criticalPenalty = CriticalAlertsCount * 8d;
        var areaPenalty = AreaHealth.Count(a => a.HealthStatus == "Critica") * 6d;
        var warningPenalty = AreaHealth.Count(a => a.HealthStatus == "Atencion") * 2d;
        var documentPenalty = AssetsWithoutDocuments > 0 && TotalAssets > 0
            ? Math.Min(12d, AssetsWithoutDocuments * 100d / TotalAssets)
            : 0d;
        var traceabilityPenalty = LicensesWithoutTraceability * 5d;

        return Math.Max(0d, Math.Round(baseScore - criticalPenalty - areaPenalty - warningPenalty - documentPenalty - traceabilityPenalty, 1));
    }

    private ObservableCollection<FollowUpAlertItem> BuildFollowUpAlerts(
        IReadOnlyCollection<Asset> assets,
        IReadOnlyCollection<SoftwareLicense> licenses,
        IReadOnlyCollection<BudgetRequest> budgetRequests)
    {
        var followUps = new List<FollowUpAlertItem>();
        var today = DateTime.Today;

        foreach (var area in AreaHealth.Where(a => a.HealthStatus != "Controlada").Take(6))
        {
            followUps.Add(new FollowUpAlertItem
            {
                Title = $"Revisar area {area.AreaName}",
                Detail = area.Summary,
                SuggestedOwner = area.SuggestedOwner,
                DueLabel = area.NextReviewLabel,
                Priority = area.HealthStatus == "Critica" ? "Alta" : "Media",
                Action = area.PriorityAction,
                Color = area.HealthColor
            });
        }

        foreach (var license in licenses
                     .Where(l => l.RenewalDate.HasValue && l.RenewalDate.Value.Date <= today.AddDays(30))
                     .OrderBy(l => l.RenewalDate)
                     .Take(4))
        {
            var days = Math.Max(0, (license.RenewalDate!.Value.Date - today).Days);
            followUps.Add(new FollowUpAlertItem
            {
                Title = $"Renovar {license.ProductName}",
                Detail = $"Proveedor {license.Vendor}. Renovacion programada para {license.RenewalDate:dd-MM-yyyy}.",
                SuggestedOwner = "Compras TI",
                DueLabel = days <= 2 ? "48 horas" : days <= 7 ? "7 dias" : "30 dias",
                Priority = days <= 7 ? "Alta" : "Media",
                Action = "Confirmar renovacion, presupuesto y continuidad del servicio.",
                Color = days <= 7 ? "#FFE74C3C" : "#FFF39C12"
            });
        }

        foreach (var asset in assets
                     .Where(a => a.Documents.Count == 0)
                     .Take(4))
        {
            followUps.Add(new FollowUpAlertItem
            {
                Title = $"Respaldar {asset.InternalCode}",
                Detail = $"{asset.Name} aun no tiene acta, garantia o evidencia cargada.",
                SuggestedOwner = "Soporte TI",
                DueLabel = "7 dias",
                Priority = "Media",
                Action = "Subir documento de entrega, garantia o evidencia fotografica.",
                Color = "#FFF39C12"
            });
        }

        foreach (var request in budgetRequests
                     .Where(b => b.Status is BudgetRequestStatus.Draft or BudgetRequestStatus.Requested)
                     .OrderBy(b => b.NeededBy ?? b.RequestedAt)
                     .Take(4))
        {
            var days = request.NeededBy.HasValue ? Math.Max(0, (request.NeededBy.Value.Date - today).Days) : 7;
            followUps.Add(new FollowUpAlertItem
            {
                Title = $"Resolver presupuesto: {request.Title}",
                Detail = $"Solicitado por {request.RequestedBy}. Necesario para {request.NeededBy:dd-MM-yyyy}.",
                SuggestedOwner = "Jefe TI",
                DueLabel = days <= 2 ? "Hoy" : days <= 7 ? "7 dias" : "30 dias",
                Priority = days <= 7 ? "Alta" : "Media",
                Action = "Definir aprobacion, rechazo o compra para evitar bloqueo operativo.",
                Color = days <= 7 ? "#FFE74C3C" : "#FF4F8EF7"
            });
        }

        return new ObservableCollection<FollowUpAlertItem>(followUps
            .OrderByDescending(f => f.Priority == "Alta")
            .ThenBy(f => f.DueLabel)
            .Take(12));
    }

    private static ObservableCollection<MonthlyPerformanceItem> BuildMonthlyPerformance(
        IReadOnlyCollection<Asset> assets,
        IReadOnlyCollection<SoftwareLicenseAssignment> licenseAssignments,
        IReadOnlyCollection<BudgetRequest> budgetRequests,
        IReadOnlyCollection<AuditLogEntry> auditEntries)
    {
        var monthStarts = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var month = DateTime.Today.AddMonths(-offset);
                return new DateTime(month.Year, month.Month, 1);
            })
            .OrderBy(month => month)
            .ToList();

        return new ObservableCollection<MonthlyPerformanceItem>(monthStarts.Select(monthStart =>
        {
            var monthEnd = monthStart.AddMonths(1);
            var monthAssets = assets.Count(a => a.CreatedAt >= monthStart && a.CreatedAt < monthEnd);
            var monthDocuments = assets.SelectMany(a => a.Documents).Count(d => d.UploadedAt >= monthStart && d.UploadedAt < monthEnd);
            var monthAssignments = licenseAssignments.Count(a =>
                (a.AssignedAt >= monthStart && a.AssignedAt < monthEnd) ||
                (a.ReleasedAt.HasValue && a.ReleasedAt.Value >= monthStart && a.ReleasedAt.Value < monthEnd));
            var monthBudgets = budgetRequests.Count(b => b.RequestedAt >= monthStart && b.RequestedAt < monthEnd);
            var monthAudit = auditEntries.Count(a => a.OccurredAt >= monthStart && a.OccurredAt < monthEnd);

            return new MonthlyPerformanceItem
            {
                Label = monthStart.ToString("MMM yy"),
                AssetsRegistered = monthAssets,
                DocumentsUploaded = monthDocuments,
                LicenseMovements = monthAssignments,
                BudgetRequests = monthBudgets,
                AuditActions = monthAudit
            };
        }));
    }

    private static ObservableCollection<CollaboratorGapItem> BuildCollaboratorGaps(
        IReadOnlyCollection<Employee> employees,
        IReadOnlyCollection<Asset> assets,
        IReadOnlyCollection<SoftwareLicenseAssignment> licenseAssignments,
        IReadOnlyCollection<AccessAccount> accessAccounts)
    {
        return new ObservableCollection<CollaboratorGapItem>(
            employees
                .Where(employee => employee.IsActive)
                .Select(employee =>
                {
                    var relatedAssetIds = accessAccounts
                        .Where(item =>
                            item.IsEnabled &&
                            item.AssetId.HasValue &&
                            (item.EmployeeId == employee.Id ||
                             (employee.DepartmentId.HasValue &&
                              item.DepartmentId == employee.DepartmentId &&
                              !item.EmployeeId.HasValue)))
                        .Select(item => item.AssetId!.Value)
                        .Distinct()
                        .ToHashSet();

                    var employeeAssets = assets
                        .Where(asset =>
                            asset.Status != AssetStatus.Retired &&
                            (asset.AssignedEmployeeId == employee.Id || relatedAssetIds.Contains(asset.Id)))
                        .DistinctBy(asset => asset.Id)
                        .ToList();

                    var accountLicenseIds = accessAccounts
                        .Where(item =>
                            item.IsEnabled &&
                            item.SoftwareLicenseId.HasValue &&
                            (item.EmployeeId == employee.Id ||
                             (employee.DepartmentId.HasValue &&
                              item.DepartmentId == employee.DepartmentId &&
                              !item.EmployeeId.HasValue)))
                        .Select(item => item.SoftwareLicenseId!.Value)
                        .Distinct()
                        .ToHashSet();

                    var employeeLicenses = licenseAssignments
                        .Where(item =>
                            item.IsActive &&
                            (item.EmployeeId == employee.Id ||
                             (item.AssetId.HasValue && relatedAssetIds.Contains(item.AssetId.Value)) ||
                             accountLicenseIds.Contains(item.SoftwareLicenseId)))
                        .DistinctBy(item => item.Id)
                        .ToList();

                    var employeeDocuments = employeeAssets.SelectMany(item => item.Documents).ToList();

                    var missingItems = new List<string>();
                    if (!employee.DepartmentId.HasValue) missingItems.Add("sin area");
                    if (string.IsNullOrWhiteSpace(employee.Email)) missingItems.Add("sin correo");
                    if (employeeAssets.Count == 0) missingItems.Add("sin activos");
                    if (employeeLicenses.Count == 0) missingItems.Add("sin licencias");
                    if (employeeAssets.Count > 0 && employeeDocuments.Count == 0) missingItems.Add("sin respaldo documental");

                    return new CollaboratorGapItem
                    {
                        CollaboratorName = employee.FullName,
                        AreaName = employee.Department?.Name ?? "Sin area",
                        MissingArea = !employee.DepartmentId.HasValue,
                        MissingEmail = string.IsNullOrWhiteSpace(employee.Email),
                        MissingAssets = employeeAssets.Count == 0,
                        MissingLicenses = employeeLicenses.Count == 0,
                        MissingDocuments = employeeAssets.Count > 0 && employeeDocuments.Count == 0,
                        AssetsAssigned = employeeAssets.Count,
                        LicensesAssigned = employeeLicenses.Sum(item => item.Quantity),
                        DocumentsAvailable = employeeDocuments.Count,
                        MissingCount = missingItems.Count,
                        MissingSummary = missingItems.Count == 0 ? "Completo" : string.Join(", ", missingItems),
                        SuggestedAction = missingItems.Count == 0
                            ? "Mantener seguimiento."
                            : employeeAssets.Count == 0
                                ? "Validar si debe tener equipo asignado o regularizar entrega."
                                : employeeDocuments.Count == 0
                                    ? "Subir acta o respaldo del equipo entregado."
                                    : "Completar datos base y trazabilidad nominal."
                    };
                })
                .OrderByDescending(item => item.MissingCount)
                .ThenBy(item => item.AreaName)
                .ThenBy(item => item.CollaboratorName));
    }

    private static ObservableCollection<AreaGapSummaryItem> BuildAreaGapSummary(
        IReadOnlyCollection<CollaboratorGapItem> collaboratorGaps)
    {
        return new ObservableCollection<AreaGapSummaryItem>(
            collaboratorGaps
                .GroupBy(item => item.AreaName)
                .OrderBy(group => group.Key)
                .Select(group => new AreaGapSummaryItem
                {
                    AreaName = group.Key,
                    TotalCollaborators = group.Count(),
                    WithoutAssets = group.Count(item => item.MissingAssets),
                    WithoutLicenses = group.Count(item => item.MissingLicenses),
                    WithoutDocuments = group.Count(item => item.MissingDocuments),
                    IncompleteProfiles = group.Count(item => item.MissingCount > 0),
                    Summary = $"Sin activos: {group.Count(item => item.MissingAssets)} | sin licencias: {group.Count(item => item.MissingLicenses)} | sin respaldo: {group.Count(item => item.MissingDocuments)}"
                }));
    }

    private static ObservableCollection<OperationalMilestoneItem> BuildUpcomingMilestones(
        IReadOnlyCollection<Asset> assets,
        IReadOnlyCollection<SoftwareLicense> licenses,
        IReadOnlyCollection<BudgetRequest> budgetRequests)
    {
        var today = DateTime.Today;
        var milestones = new List<OperationalMilestoneItem>();

        milestones.AddRange(licenses
            .Where(l => l.RenewalDate.HasValue && l.RenewalDate.Value.Date >= today && l.RenewalDate.Value.Date <= today.AddDays(60))
            .OrderBy(l => l.RenewalDate)
            .Take(6)
            .Select(license => new OperationalMilestoneItem
            {
                Title = $"Renovar {license.ProductName}",
                Category = "Licencias",
                DueDateLabel = license.RenewalDate!.Value.ToString("dd-MM-yyyy"),
                Owner = "Compras TI",
                Detail = $"Proveedor {license.Vendor}. {license.AvailableSeats} asiento(s) disponibles.",
                Priority = license.RenewalDate.Value.Date <= today.AddDays(7) ? "Alta" : "Media",
                Color = license.RenewalDate.Value.Date <= today.AddDays(7) ? "#FFE74C3C" : "#FFF39C12"
            }));

        milestones.AddRange(assets
            .Where(a => a.WarrantyExpiration.HasValue && a.WarrantyExpiration.Value.Date >= today && a.WarrantyExpiration.Value.Date <= today.AddDays(60))
            .OrderBy(a => a.WarrantyExpiration)
            .Take(6)
            .Select(asset => new OperationalMilestoneItem
            {
                Title = $"Garantia de {asset.InternalCode}",
                Category = "Activos",
                DueDateLabel = asset.WarrantyExpiration!.Value.ToString("dd-MM-yyyy"),
                Owner = "Soporte TI",
                Detail = $"{asset.Name} en {asset.Location ?? "ubicacion no registrada"}.",
                Priority = asset.WarrantyExpiration.Value.Date <= today.AddDays(7) ? "Alta" : "Media",
                Color = asset.WarrantyExpiration.Value.Date <= today.AddDays(7) ? "#FFE74C3C" : "#FF4F8EF7"
            }));

        milestones.AddRange(budgetRequests
            .Where(b => b.Status is BudgetRequestStatus.Draft or BudgetRequestStatus.Requested)
            .Where(b => !b.NeededBy.HasValue || b.NeededBy.Value.Date <= today.AddDays(60))
            .OrderBy(b => b.NeededBy ?? b.RequestedAt)
            .Take(6)
            .Select(request => new OperationalMilestoneItem
            {
                Title = request.Title,
                Category = "Presupuesto",
                DueDateLabel = (request.NeededBy ?? request.RequestedAt).ToString("dd-MM-yyyy"),
                Owner = "Jefe TI",
                Detail = $"Solicitado por {request.RequestedBy}. Total estimado {request.CurrencyCode} {request.EstimatedTotal:N0}.",
                Priority = request.NeededBy.HasValue && request.NeededBy.Value.Date <= today.AddDays(7) ? "Alta" : "Media",
                Color = request.NeededBy.HasValue && request.NeededBy.Value.Date <= today.AddDays(7) ? "#FFE74C3C" : "#FF2ECC71"
            }));

        return new ObservableCollection<OperationalMilestoneItem>(milestones
            .OrderByDescending(item => item.Priority == "Alta")
            .ThenBy(item => item.DueDateLabel)
            .Take(10));
    }

    private static (string Status, string Detail) BuildMonthlyMomentum(IReadOnlyList<MonthlyPerformanceItem> monthlyPerformance)
    {
        if (monthlyPerformance.Count < 2)
        {
            return ("Estable", "Aun no hay suficiente historial para comparar meses.");
        }

        var current = monthlyPerformance[^1];
        var previous = monthlyPerformance[^2];
        var delta = current.TotalActions - previous.TotalActions;

        if (delta >= 3)
        {
            return ("Mejorando", $"Este mes lleva {delta} gestiones mas que el anterior.");
        }

        if (delta <= -3)
        {
            return ("Atencion", $"Este mes lleva {-delta} gestiones menos que el anterior.");
        }

        return ("Estable", "La carga de gestion se mantiene similar al mes anterior.");
    }

    private string BuildExecutiveReportHtml()
    {
        var summaryRows = string.Join(Environment.NewLine, ExecutiveSummary.Select(item => $"""
            <div class="metric-card">
              <div class="metric-label">{item.Label}</div>
              <div class="metric-value" style="color:{item.Color};">{item.Value}</div>
              <div class="metric-detail">{item.Detail}</div>
            </div>
            """));

        var alertsRows = string.Join(Environment.NewLine, AlertFeed.Select(alert => $"""
            <tr>
              <td>{Html(alert.Title)}</td>
              <td>{Html(alert.Severity)}</td>
              <td>{Html(alert.Detail)}</td>
            </tr>
            """));

        var areaRows = string.Join(Environment.NewLine, AreaHealth.Select(area => $"""
            <tr>
              <td>{Html(area.AreaName)}</td>
              <td>{area.TotalAssets}</td>
              <td>{area.ControlCoveragePercentage:N1}%</td>
              <td>{Html(area.HealthStatus)}</td>
              <td>{area.OpenIssues}</td>
              <td>{Html(area.PriorityAction)}</td>
            </tr>
            """));

        var followUpRows = string.Join(Environment.NewLine, FollowUpAlerts.Select(item => $"""
            <tr>
              <td>{Html(item.Title)}</td>
              <td>{Html(item.SuggestedOwner)}</td>
              <td>{Html(item.DueLabel)}</td>
              <td>{Html(item.Priority)}</td>
              <td>{Html(item.Action)}</td>
            </tr>
            """));

        var monthlyRows = string.Join(Environment.NewLine, MonthlyPerformance.Select(item => $"""
            <tr>
              <td>{Html(item.Label)}</td>
              <td>{item.AssetsRegistered}</td>
              <td>{item.DocumentsUploaded}</td>
              <td>{item.LicenseMovements}</td>
              <td>{item.BudgetRequests}</td>
              <td>{item.AuditActions}</td>
              <td>{item.TotalActions}</td>
            </tr>
            """));

        return $$"""
        <!doctype html>
        <html lang="es">
        <head>
          <meta charset="utf-8" />
          <title>Informe ejecutivo TI - {{Html(_currentCompanyName)}}</title>
          <style>
            body { font-family: "Segoe UI", Arial, sans-serif; background:#f4f7fb; color:#162033; margin:0; padding:32px; }
            .sheet { background:#ffffff; border-radius:18px; padding:28px; box-shadow:0 16px 40px rgba(15,23,42,.08); }
            h1 { margin:0 0 8px 0; font-size:30px; }
            .subtitle { color:#52637a; margin-bottom:24px; }
            .hero { display:grid; grid-template-columns:repeat(4, minmax(180px,1fr)); gap:14px; margin-bottom:28px; }
            .metric-card { background:#0f172a; color:#f8fafc; border-radius:14px; padding:16px; min-height:110px; }
            .metric-label { font-size:12px; text-transform:uppercase; letter-spacing:.08em; opacity:.8; }
            .metric-value { font-size:24px; font-weight:700; margin-top:8px; }
            .metric-detail { font-size:13px; color:#cbd5e1; margin-top:8px; line-height:1.4; }
            .section { margin-top:26px; }
            .section h2 { margin:0 0 10px 0; font-size:20px; }
            table { width:100%; border-collapse:collapse; background:#fff; }
            th, td { text-align:left; padding:12px; border-bottom:1px solid #e2e8f0; vertical-align:top; }
            th { background:#ecfdf5; color:#0f172a; font-size:12px; text-transform:uppercase; letter-spacing:.06em; }
            .footer { margin-top:26px; color:#52637a; font-size:13px; }
          </style>
        </head>
        <body>
          <div class="sheet">
            <h1>Informe ejecutivo TI</h1>
            <div class="subtitle">{{Html(_currentCompanyName)}} | Generado el {{DateTime.Now:dd-MM-yyyy HH:mm}}</div>

            <div class="hero">
              {{summaryRows}}
            </div>

            <div class="section">
              <h2>Riesgos y alertas</h2>
              <table>
                <thead>
                  <tr>
                    <th>Alerta</th>
                    <th>Severidad</th>
                    <th>Detalle</th>
                  </tr>
                </thead>
                <tbody>
                  {{alertsRows}}
                </tbody>
              </table>
            </div>

            <div class="section">
              <h2>Salud por area</h2>
              <table>
                <thead>
                  <tr>
                    <th>Area</th>
                    <th>Activos</th>
                    <th>Cobertura</th>
                    <th>Estado</th>
                    <th>Observaciones</th>
                    <th>Accion prioritaria</th>
                  </tr>
                </thead>
                <tbody>
                  {{areaRows}}
                </tbody>
              </table>
            </div>

            <div class="section">
              <h2>Comparativo mensual</h2>
              <table>
                <thead>
                  <tr>
                    <th>Mes</th>
                    <th>Activos</th>
                    <th>Documentos</th>
                    <th>Mov. licencias</th>
                    <th>Presupuestos</th>
                    <th>Bitacora</th>
                    <th>Total</th>
                  </tr>
                </thead>
                <tbody>
                  {{monthlyRows}}
                </tbody>
              </table>
            </div>

            <div class="section">
              <h2>Bandeja de seguimiento</h2>
              <table>
                <thead>
                  <tr>
                    <th>Seguimiento</th>
                    <th>Responsable sugerido</th>
                    <th>Compromiso</th>
                    <th>Prioridad</th>
                    <th>Accion</th>
                  </tr>
                </thead>
                <tbody>
                  {{followUpRows}}
                </tbody>
              </table>
            </div>

            <div class="footer">
              Este informe resume control operativo, presupuesto y trazabilidad para jefatura TI.
            </div>
          </div>
        </body>
        </html>
        """;
    }

    private string BuildOperationalGapsReportHtml()
    {
        var areaRows = string.Join(Environment.NewLine, AreaGapSummary.Select(item => $"""
            <tr>
              <td>{Html(item.AreaName)}</td>
              <td>{item.TotalCollaborators}</td>
              <td>{item.WithoutAssets}</td>
              <td>{item.WithoutLicenses}</td>
              <td>{item.WithoutDocuments}</td>
              <td>{item.IncompleteProfiles}</td>
              <td>{Html(item.Summary)}</td>
            </tr>
            """));

        var collaboratorRows = string.Join(Environment.NewLine, CollaboratorGaps.Select(item => $"""
            <tr>
              <td>{Html(item.CollaboratorName)}</td>
              <td>{Html(item.AreaName)}</td>
              <td>{item.AssetsAssigned}</td>
              <td>{item.LicensesAssigned}</td>
              <td>{item.DocumentsAvailable}</td>
              <td>{item.MissingCount}</td>
              <td>{Html(item.MissingSummary)}</td>
              <td>{Html(item.SuggestedAction)}</td>
            </tr>
            """));

        return $$"""
        <!doctype html>
        <html lang="es">
        <head>
          <meta charset="utf-8" />
          <title>Reporte operativo de brechas - {{Html(_currentCompanyName)}}</title>
          <style>
            body { font-family: "Segoe UI", Arial, sans-serif; background:#f4f7fb; color:#162033; margin:0; padding:32px; }
            .sheet { background:#ffffff; border-radius:8px; padding:28px; border:1px solid #d9e1ec; }
            h1 { margin:0 0 8px 0; font-size:30px; }
            .subtitle { color:#52637a; margin-bottom:24px; }
            .summary { display:grid; grid-template-columns:repeat(4, minmax(180px,1fr)); gap:14px; margin-bottom:24px; }
            .metric { border:1px solid #d9e1ec; padding:16px; background:#f8fbff; }
            .metric-label { font-size:12px; text-transform:uppercase; color:#52637a; }
            .metric-value { font-size:26px; font-weight:700; margin-top:6px; }
            table { width:100%; border-collapse:collapse; background:#fff; }
            th, td { text-align:left; padding:12px; border-bottom:1px solid #e2e8f0; vertical-align:top; }
            th { background:#eff6ff; color:#0f172a; font-size:12px; text-transform:uppercase; letter-spacing:.06em; }
            .section { margin-top:24px; }
          </style>
        </head>
        <body>
          <div class="sheet">
            <h1>Reporte operativo de brechas</h1>
            <div class="subtitle">{{Html(_currentCompanyName)}} | Generado el {{DateTime.Now:dd/MM/yyyy HH:mm}}</div>

            <div class="summary">
              <div class="metric"><div class="metric-label">Colaboradores con brechas</div><div class="metric-value">{{CollaboratorsWithGaps}}</div></div>
              <div class="metric"><div class="metric-label">Sin activos</div><div class="metric-value">{{CollaboratorsMissingAssets}}</div></div>
              <div class="metric"><div class="metric-label">Sin licencias</div><div class="metric-value">{{CollaboratorsMissingLicenses}}</div></div>
              <div class="metric"><div class="metric-label">Sin respaldo</div><div class="metric-value">{{CollaboratorsMissingDocuments}}</div></div>
            </div>

            <div class="section">
              <h2>Dato duro consolidado</h2>
              <table>
                <thead>
                  <tr>
                    <th>Indicador</th>
                    <th>Cantidad</th>
                  </tr>
                </thead>
                <tbody>
                  <tr><td>Colaboradores sin activos</td><td>{{CollaboratorsMissingAssets}}</td></tr>
                  <tr><td>Colaboradores sin licencias</td><td>{{CollaboratorsMissingLicenses}}</td></tr>
                  <tr><td>Colaboradores sin respaldo documental</td><td>{{CollaboratorsMissingDocuments}}</td></tr>
                  <tr><td>Colaboradores sin area</td><td>{{CollaboratorsMissingArea}}</td></tr>
                  <tr><td>Colaboradores sin correo</td><td>{{CollaboratorsMissingEmail}}</td></tr>
                </tbody>
              </table>
            </div>

            <div class="section">
              <h2>Brechas por area</h2>
              <table>
                <thead>
                  <tr>
                    <th>Area</th>
                    <th>Colaboradores</th>
                    <th>Sin activos</th>
                    <th>Sin licencias</th>
                    <th>Sin respaldo</th>
                    <th>Perfiles incompletos</th>
                    <th>Resumen</th>
                  </tr>
                </thead>
                <tbody>{{areaRows}}</tbody>
              </table>
            </div>

            <div class="section">
              <h2>Detalle por colaborador</h2>
              <table>
                <thead>
                  <tr>
                    <th>Colaborador</th>
                    <th>Area</th>
                    <th>Activos</th>
                    <th>Licencias</th>
                    <th>Documentos</th>
                    <th>Brechas</th>
                    <th>Faltantes</th>
                    <th>Accion sugerida</th>
                  </tr>
                </thead>
                <tbody>{{collaboratorRows}}</tbody>
              </table>
            </div>
          </div>
        </body>
        </html>
        """;
    }

    private static string BuildAreaSummary(int totalAssets, double coverage, int withoutResponsible, int withoutCostCenter, int expiringWarranties)
    {
        return $"Activos: {totalAssets}. Cobertura {coverage:N1}%. Sin responsable: {withoutResponsible}. Sin centro: {withoutCostCenter}. Garantias por vencer: {expiringWarranties}.";
    }

    private static string SanitizeFileName(string value)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        return new string(value.Select(ch => invalidChars.Contains(ch) ? '-' : ch).ToArray());
    }

    private static string Html(string value) => System.Net.WebUtility.HtmlEncode(value);
}
