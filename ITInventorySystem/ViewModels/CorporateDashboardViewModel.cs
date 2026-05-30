using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public partial class CorporateDashboardViewModel : BaseViewModel
{
    private readonly ICorporateDashboardService _corporateDashboardService;
    private readonly IDialogService _dialogService;
    private CorporateDashboardSummary? _lastSummary;

    [ObservableProperty] private int totalCompanies;
    [ObservableProperty] private int activeCompanies;
    [ObservableProperty] private int totalAssets;
    [ObservableProperty] private int assetsWithoutResponsible;
    [ObservableProperty] private int assetsWithoutCostCenter;
    [ObservableProperty] private int assetsWithoutDepartment;
    [ObservableProperty] private int warrantiesExpiringSoon;
    [ObservableProperty] private int licensesExpiringSoon;
    [ObservableProperty] private decimal totalAnnualLicenseCost;
    [ObservableProperty] private decimal totalApprovedSpend;
    [ObservableProperty] private decimal totalBudgetCapacity;
    [ObservableProperty] private double controlCoveragePercentage;
    [ObservableProperty] private int criticalAlertsCount;
    [ObservableProperty] private int openBudgetRequests;
    [ObservableProperty] private int assetsWithoutDocuments;
    [ObservableProperty] private int licenseAssignmentsCount;
    [ObservableProperty] private double executiveReadinessScore;
    [ObservableProperty] private string executiveStatus = "Operativo";

    [ObservableProperty] private ObservableCollection<BarMetricItem> assetsByCompany = [];
    [ObservableProperty] private ObservableCollection<BarMetricItem> spendByCompany = [];
    [ObservableProperty] private ObservableCollection<CorporateCompanyHealthSnapshot> companySummaries = [];
    [ObservableProperty] private ObservableCollection<CorporateCostCenterSummary> costCenterPressure = [];
    [ObservableProperty] private ObservableCollection<AlertFeedItem> alertFeed = [];
    [ObservableProperty] private ObservableCollection<AuditLogEntry> recentAuditEntries = [];

    public decimal AvailableBudgetBalance => TotalBudgetCapacity - TotalApprovedSpend;

    public CorporateDashboardViewModel(ICorporateDashboardService corporateDashboardService, IDialogService dialogService)
    {
        _corporateDashboardService = corporateDashboardService;
        _dialogService = dialogService;
        Title = "Vista corporativa";
    }

    [RelayCommand]
    public async Task LoadData()
    {
        try
        {
            IsBusy = true;
            var summary = await _corporateDashboardService.GetSummaryAsync().ConfigureAwait(false);
            _lastSummary = summary;

            TotalCompanies = summary.TotalCompanies;
            ActiveCompanies = summary.ActiveCompanies;
            TotalAssets = summary.TotalAssets;
            AssetsWithoutResponsible = summary.AssetsWithoutResponsible;
            AssetsWithoutCostCenter = summary.AssetsWithoutCostCenter;
            AssetsWithoutDepartment = summary.AssetsWithoutDepartment;
            WarrantiesExpiringSoon = summary.WarrantiesExpiringSoon;
            LicensesExpiringSoon = summary.LicensesExpiringSoon;
            TotalAnnualLicenseCost = summary.TotalAnnualLicenseCost;
            TotalApprovedSpend = summary.TotalApprovedSpend;
            TotalBudgetCapacity = summary.TotalBudgetCapacity;
            ControlCoveragePercentage = summary.ControlCoveragePercentage;
            CriticalAlertsCount = summary.CriticalAlertsCount;
            OpenBudgetRequests = summary.OpenBudgetRequests;
            AssetsWithoutDocuments = summary.AssetsWithoutDocuments;
            LicenseAssignmentsCount = summary.LicenseAssignmentsCount;
            ExecutiveReadinessScore = summary.ExecutiveReadinessScore;
            ExecutiveStatus = summary.ExecutiveStatus;
            OnPropertyChanged(nameof(AvailableBudgetBalance));

            CompanySummaries = new ObservableCollection<CorporateCompanyHealthSnapshot>(summary.Companies);
            CostCenterPressure = new ObservableCollection<CorporateCostCenterSummary>(summary.CostCenters);
            RecentAuditEntries = new ObservableCollection<AuditLogEntry>(summary.RecentAuditEntries);

            AssetsByCompany.Clear();
            var maxAssets = Math.Max(1, summary.Companies.Select(c => c.TotalAssets).DefaultIfEmpty(0).Max());
            foreach (var company in summary.Companies.OrderByDescending(c => c.TotalAssets).Take(6))
            {
                AssetsByCompany.Add(new BarMetricItem
                {
                    Label = company.CompanyName,
                    ValueText = $"{company.TotalAssets} activos",
                    Percentage = Math.Round(company.TotalAssets * 100d / maxAssets, 1),
                    Color = "#FF4F8EF7",
                    Description = $"{company.ControlCoveragePercentage:N1}% con control completo"
                });
            }

            SpendByCompany.Clear();
            var maxSpend = Math.Max(1m, summary.Companies.Select(c => c.ApprovedSpend).DefaultIfEmpty(0m).Max());
            foreach (var company in summary.Companies.OrderByDescending(c => c.ApprovedSpend).Take(6))
            {
                SpendByCompany.Add(new BarMetricItem
                {
                    Label = company.CompanyName,
                    ValueText = $"CLP {company.ApprovedSpend:N0}",
                    Percentage = maxSpend == 0m ? 0d : Math.Round((double)(company.ApprovedSpend / maxSpend * 100m), 1),
                    Color = "#FF2ECC71",
                    Description = $"Uso anual {company.BudgetUsagePercentage:N1}%"
                });
            }

            AlertFeed.Clear();
            foreach (var alert in summary.Alerts)
            {
                AlertFeed.Add(new AlertFeedItem
                {
                    Title = alert.Title,
                    Detail = alert.Detail,
                    Severity = alert.Severity,
                    Color = alert.Color
                });
            }

            if (AlertFeed.Count == 0)
            {
                AlertFeed.Add(new AlertFeedItem
                {
                    Title = "Sin alertas criticas",
                    Detail = "No hay desbordes presupuestarios ni vencimientos urgentes entre las empresas registradas.",
                    Severity = "Controlado",
                    Color = "#FF2ECC71"
                });
            }

            StatusMessage = $"Vista corporativa cargada: {TotalCompanies} empresa(s), {TotalAssets} activo(s).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al cargar la vista corporativa: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ExportExecutiveReport()
    {
        if (_lastSummary == null)
        {
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        }

        if (_lastSummary == null)
        {
            return;
        }

        var path = await _dialogService.ShowSaveFileDialogAsync("HTML Files (*.html)|*.html", "reporte-corporativo-ti.html")
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var html = BuildExecutiveReportHtml(_lastSummary);
        await File.WriteAllTextAsync(path, html, Encoding.UTF8).ConfigureAwait(false);
        await _dialogService.ShowMessageAsync("Reporte exportado", $"Se genero el informe ejecutivo en:\n{path}").ConfigureAwait(false);
    }

    private static string BuildExecutiveReportHtml(CorporateDashboardSummary summary)
    {
        var companiesHtml = string.Join(Environment.NewLine, summary.Companies.Select(company => $"""
            <tr>
              <td>{Html(company.CompanyName)}</td>
              <td>{Html(company.CompanyCode)}</td>
              <td>{company.TotalAssets:N0}</td>
              <td>{company.ControlCoveragePercentage:N1}%</td>
              <td>{company.AssetsWithoutResponsible:N0}</td>
              <td>{company.AssetsWithoutDocuments:N0}</td>
              <td>CLP {company.ApprovedSpend:N0}</td>
            </tr>
            """));

        var alertsHtml = string.Join(Environment.NewLine, summary.Alerts.Select(alert => $"""
            <li><strong>{Html(alert.Title)}</strong><br>{Html(alert.Detail)}</li>
            """));

        var auditHtml = string.Join(Environment.NewLine, summary.RecentAuditEntries.Select(entry => $"""
            <tr>
              <td>{entry.DisplayTime}</td>
              <td>{Html(entry.Company?.Code ?? "-")}</td>
              <td>{Html(entry.Action)}</td>
              <td>{Html(entry.Summary)}</td>
              <td>{Html(entry.Severity)}</td>
            </tr>
            """));

        return $$"""
        <!doctype html>
        <html lang="es">
        <head>
          <meta charset="utf-8" />
          <title>Reporte corporativo TI</title>
          <style>
            body { font-family: "Segoe UI", Arial, sans-serif; margin: 32px; color: #172033; background: #f6f8fc; }
            .hero { background: linear-gradient(135deg, #172033, #253350); color: white; padding: 24px; border-radius: 16px; }
            .grid { display: grid; grid-template-columns: repeat(4, minmax(160px, 1fr)); gap: 12px; margin: 20px 0; }
            .card { background: white; border: 1px solid #d9e1ef; border-radius: 12px; padding: 16px; }
            h1, h2 { margin: 0 0 10px 0; }
            table { width: 100%; border-collapse: collapse; background: white; border-radius: 12px; overflow: hidden; }
            th, td { border: 1px solid #d9e1ef; padding: 10px; text-align: left; }
            th { background: #edf3ff; }
            ul { background: white; border: 1px solid #d9e1ef; border-radius: 12px; padding: 18px 24px; }
            li { margin-bottom: 12px; }
            .section { margin-top: 24px; }
          </style>
        </head>
        <body>
          <div class="hero">
            <h1>Reporte corporativo TI</h1>
            <div>Estado ejecutivo: {{Html(summary.ExecutiveStatus)}} | Preparacion {{summary.ExecutiveReadinessScore:N1}}%</div>
          </div>

          <div class="grid">
            <div class="card"><strong>Empresas</strong><br>{{summary.TotalCompanies:N0}}</div>
            <div class="card"><strong>Activos</strong><br>{{summary.TotalAssets:N0}}</div>
            <div class="card"><strong>Alertas criticas</strong><br>{{summary.CriticalAlertsCount:N0}}</div>
            <div class="card"><strong>Presupuestos abiertos</strong><br>{{summary.OpenBudgetRequests:N0}}</div>
            <div class="card"><strong>Cobertura</strong><br>{{summary.ControlCoveragePercentage:N1}}%</div>
            <div class="card"><strong>Activos sin documentos</strong><br>{{summary.AssetsWithoutDocuments:N0}}</div>
            <div class="card"><strong>Asignaciones de licencias</strong><br>{{summary.LicenseAssignmentsCount:N0}}</div>
            <div class="card"><strong>Costo anual licencias</strong><br>CLP {{summary.TotalAnnualLicenseCost:N0}}</div>
          </div>

          <div class="section">
            <h2>Alertas transversales</h2>
            <ul>
              {{alertsHtml}}
            </ul>
          </div>

          <div class="section">
            <h2>Resumen por empresa</h2>
            <table>
              <thead>
                <tr>
                  <th>Empresa</th>
                  <th>Codigo</th>
                  <th>Activos</th>
                  <th>Cobertura</th>
                  <th>Sin responsable</th>
                  <th>Sin documentos</th>
                  <th>Gasto aprobado</th>
                </tr>
              </thead>
              <tbody>
                {{companiesHtml}}
              </tbody>
            </table>
          </div>

          <div class="section">
            <h2>Bitacora reciente</h2>
            <table>
              <thead>
                <tr>
                  <th>Fecha</th>
                  <th>Empresa</th>
                  <th>Accion</th>
                  <th>Resumen</th>
                  <th>Severidad</th>
                </tr>
              </thead>
              <tbody>
                {{auditHtml}}
              </tbody>
            </table>
          </div>
        </body>
        </html>
        """;
    }

    private static string Html(string? value) => System.Net.WebUtility.HtmlEncode(value ?? string.Empty);
}
