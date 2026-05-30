using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Helpers;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public enum OperationsWorkspaceSection
{
    Overview,
    Coding,
    Licensing,
    Operations,
    Renewals,
    Governance
}

public partial class OperationsViewModel : BaseViewModel
{
    private readonly IOperationsService _operationsService;
    private readonly IDialogService _dialogService;
    private readonly ICompanyService _companyService;
    private readonly IBudgetService _budgetService;
    private int _currentCompanyId;
    private string _currentCompanyCode = "EMP";

    [ObservableProperty] private ObservableCollection<AssetCategoryRule> categoryRules = [];
    [ObservableProperty] private ObservableCollection<SoftwareLicense> softwareLicenses = [];
    [ObservableProperty] private ObservableCollection<SoftwareLicenseAssignment> softwareLicenseAssignments = [];
    [ObservableProperty] private ObservableCollection<AssetAssignment> recentAssignments = [];
    [ObservableProperty] private ObservableCollection<AssetDocument> recentDocuments = [];
    [ObservableProperty] private ObservableCollection<AuditLogEntry> recentAuditEntries = [];
    [ObservableProperty] private ObservableCollection<MaintenanceRecord> recentMaintenanceRecords = [];
    [ObservableProperty] private ObservableCollection<ContractRenewal> contractRenewals = [];
    [ObservableProperty] private ObservableCollection<AssetFinancialInsight> assetFinancialInsights = [];
    [ObservableProperty] private ObservableCollection<EmployeeOffboarding> employeeOffboardings = [];
    [ObservableProperty] private ObservableCollection<Vendor> vendors = [];
    [ObservableProperty] private ObservableCollection<CostCenterAccount> costCenters = [];
    [ObservableProperty] private ObservableCollection<Employee> employees = [];
    [ObservableProperty] private ObservableCollection<Asset> assets = [];
    [ObservableProperty] private ObservableCollection<AccessAccount> accessAccounts = [];

    [ObservableProperty] private AssetCategory selectedCategory = AssetCategory.PC;
    [ObservableProperty] private string categoryPrefix = "PC";
    [ObservableProperty] private int nextSequence = 1;

    [ObservableProperty] private string licenseProductName = string.Empty;
    [ObservableProperty] private string licenseVendor = string.Empty;
    [ObservableProperty] private Vendor? selectedVendor;
    [ObservableProperty] private int seatsPurchased = 1;
    [ObservableProperty] private int seatsAssigned;
    [ObservableProperty] private DateTime? renewalDate = DateTime.Today.AddYears(1);
    [ObservableProperty] private BillingCycle billingCycle = BillingCycle.Annual;
    [ObservableProperty] private decimal costPerCycle;
    [ObservableProperty] private string? licenseCostCenter;
    [ObservableProperty] private CostCenterAccount? selectedLicenseCostCenter;
    [ObservableProperty] private string? licenseNotes;
    [ObservableProperty] private SoftwareLicense? selectedSoftwareLicense;
    [ObservableProperty] private SoftwareLicense? selectedAssignmentLicense;
    [ObservableProperty] private SoftwareLicenseAssignment? selectedLicenseAssignment;
    [ObservableProperty] private Employee? selectedAssignmentEmployee;
    [ObservableProperty] private Asset? selectedAssignmentAsset;
    [ObservableProperty] private int assignmentQuantity = 1;
    [ObservableProperty] private string? assignmentNotes;
    [ObservableProperty] private string? manualAssignmentTarget;
    [ObservableProperty] private SoftwareLicenseAssignment? reassignmentSource;
    [ObservableProperty] private Asset? selectedMaintenanceAsset;
    [ObservableProperty] private MaintenanceType maintenanceType = MaintenanceType.Preventive;
    [ObservableProperty] private MaintenanceStatus maintenanceStatus = MaintenanceStatus.InProgress;
    [ObservableProperty] private string maintenanceDescription = string.Empty;
    [ObservableProperty] private string maintenancePerformedBy = "Area TI";
    [ObservableProperty] private string? maintenanceVendorName;
    [ObservableProperty] private string? maintenanceTicketNumber;
    [ObservableProperty] private string? maintenanceDiagnosis;
    [ObservableProperty] private decimal? maintenanceCost;
    [ObservableProperty] private DateTime? maintenanceReceivedAt = DateTime.Today;
    [ObservableProperty] private DateTime? maintenancePerformedAt = DateTime.Today;
    [ObservableProperty] private DateTime? maintenanceReturnedAt;
    [ObservableProperty] private DateTime? maintenanceNextDate = DateTime.Today.AddMonths(3);
    [ObservableProperty] private string? maintenanceNotes;
    [ObservableProperty] private Asset? selectedLoanAsset;
    [ObservableProperty] private Employee? selectedLoanEmployee;
    [ObservableProperty] private string? loanResponsibleName;
    [ObservableProperty] private DateTime? loanDueDate = DateTime.Today.AddDays(7);
    [ObservableProperty] private string? loanNotes;
    [ObservableProperty] private AssetAssignment? selectedLoanAssignment;
    [ObservableProperty] private Asset? selectedRetireAsset;
    [ObservableProperty] private string retireReason = string.Empty;
    [ObservableProperty] private Asset? selectedRenewalAsset;
    [ObservableProperty] private RenewalKind renewalKind = RenewalKind.Warranty;
    [ObservableProperty] private string renewalName = string.Empty;
    [ObservableProperty] private string? renewalVendorName;
    [ObservableProperty] private string? renewalReferenceCode;
    [ObservableProperty] private DateTime? renewalStartDate = DateTime.Today;
    [ObservableProperty] private DateTime? renewalEndDate = DateTime.Today.AddYears(1);
    [ObservableProperty] private int renewalAlertDays = 30;
    [ObservableProperty] private decimal? renewalAnnualCost;
    [ObservableProperty] private string? renewalNotes;
    [ObservableProperty] private Employee? selectedOffboardingEmployee;
    [ObservableProperty] private DateTime? offboardingExitDate = DateTime.Today.AddDays(7);
    [ObservableProperty] private bool offboardingReturnedLaptop = true;
    [ObservableProperty] private bool offboardingReturnedPhone;
    [ObservableProperty] private bool offboardingRecoveredOtherAssets = true;
    [ObservableProperty] private bool offboardingClosedAccounts = true;
    [ObservableProperty] private bool offboardingReleasedLicenses = true;
    [ObservableProperty] private string? offboardingNotes;

    [ObservableProperty] private int configuredCategoriesCount;
    [ObservableProperty] private int totalLicenses;
    [ObservableProperty] private int expiringLicensesCount;
    [ObservableProperty] private int totalDocuments;
    [ObservableProperty] private int openAssignments;
    [ObservableProperty] private int totalLicenseAssignments;
    [ObservableProperty] private int criticalAuditItems;
    [ObservableProperty] private int maintenanceOpenCount;
    [ObservableProperty] private int activeLoansCount;
    [ObservableProperty] private int renewalsDueSoonCount;
    [ObservableProperty] private int offboardingOpenCount;
    [ObservableProperty] private int replacementReviewCount;
    [ObservableProperty] private OperationsWorkspaceSection activeSection = OperationsWorkspaceSection.Overview;

    public string CodeRulePreview => $"{_currentCompanyCode}-{CategoryPrefix.Trim().ToUpperInvariant()}-{Math.Max(1, NextSequence):D5}";
    public bool ShowOverviewSection => ActiveSection == OperationsWorkspaceSection.Overview;
    public bool ShowCodingSection => ActiveSection == OperationsWorkspaceSection.Coding;
    public bool ShowLicensingSection => ActiveSection == OperationsWorkspaceSection.Licensing;
    public bool ShowCodingOrLicensingWorkspace => ShowCodingSection || ShowLicensingSection;
    public bool ShowOperationsSection => ActiveSection == OperationsWorkspaceSection.Operations;
    public bool ShowRenewalsSection => ActiveSection == OperationsWorkspaceSection.Renewals;
    public bool ShowGovernanceSection => ActiveSection == OperationsWorkspaceSection.Governance;
    public string ActiveSectionSummary => ActiveSection switch
    {
        OperationsWorkspaceSection.Coding => "Familias base, siglas y correlativos automáticos.",
        OperationsWorkspaceSection.Licensing => "Compra, asignación, liberación y trazabilidad de licencias.",
        OperationsWorkspaceSection.Operations => "Documentos, mantenciones, préstamos y baja de activos.",
        OperationsWorkspaceSection.Renewals => "Garantías, SLA, dominios, certificados y vencimientos.",
        OperationsWorkspaceSection.Governance => "TCO, depreciación, reemplazo y salida de colaboradores.",
        _ => "Selecciona un bloque para trabajar sin mezclar toda la operación en una sola pantalla."
    };
    public DateTime RenewalDateValue
    {
        get => RenewalDate ?? DateTime.Today;
        set => RenewalDate = value;
    }
    public int LicenseAvailableSeatsPreview => Math.Max(0, SeatsPurchased - SeatsAssigned);
    public string LicenseUsagePreview => $"{SeatsAssigned} en uso de {SeatsPurchased}";
    public bool IsEditingLicense => SelectedSoftwareLicense != null;
    public string SaveLicenseLabel => IsEditingLicense ? "Guardar cambios licencia" : "Agregar licencia";
    public int SelectedLicenseAvailableSeats =>
        SelectedAssignmentLicense == null
            ? 0
            : SelectedAssignmentLicense.AvailableSeats + (ReassignmentSource?.SoftwareLicenseId == SelectedAssignmentLicense.Id ? ReassignmentSource.Quantity : 0);
    public bool IsReassigning => ReassignmentSource != null;
    public string AssignmentActionLabel => IsReassigning ? "Confirmar reasignacion" : "Asignar";
    public string AssignmentPanelTitle => IsReassigning ? "Reasignar licencia" : "Asignacion real de licencias";
    public string LicenseAssignmentTargetPreview =>
        SelectedAssignmentEmployee?.FullName
        ?? SelectedAssignmentAsset?.DisplayLabel
        ?? ManualAssignmentTarget?.Trim()
        ?? "Selecciona persona, equipo o referencia manual";
    public DateTime MaintenanceReceivedAtValue
    {
        get => MaintenanceReceivedAt ?? DateTime.Today;
        set => MaintenanceReceivedAt = value;
    }
    public DateTime MaintenancePerformedAtValue
    {
        get => MaintenancePerformedAt ?? DateTime.Today;
        set => MaintenancePerformedAt = value;
    }
    public DateTime MaintenanceReturnedAtValue
    {
        get => MaintenanceReturnedAt ?? DateTime.Today;
        set => MaintenanceReturnedAt = value;
    }
    public DateTime MaintenanceNextDateValue
    {
        get => MaintenanceNextDate ?? DateTime.Today.AddMonths(3);
        set => MaintenanceNextDate = value;
    }
    public DateTime LoanDueDateValue
    {
        get => LoanDueDate ?? DateTime.Today.AddDays(7);
        set => LoanDueDate = value;
    }
    public DateTime RenewalStartDateValue
    {
        get => RenewalStartDate ?? DateTime.Today;
        set => RenewalStartDate = value;
    }
    public DateTime RenewalEndDateValue
    {
        get => RenewalEndDate ?? DateTime.Today.AddYears(1);
        set => RenewalEndDate = value;
    }
    public DateTime OffboardingExitDateValue
    {
        get => OffboardingExitDate ?? DateTime.Today.AddDays(7);
        set => OffboardingExitDate = value;
    }

    public OperationsViewModel(
        IOperationsService operationsService,
        IDialogService dialogService,
        ICompanyService companyService,
        IBudgetService budgetService)
    {
        _operationsService = operationsService;
        _dialogService = dialogService;
        _companyService = companyService;
        _budgetService = budgetService;
        Title = "Centro operacional";
    }

    public void SetCurrentCompany(int companyId)
    {
        _currentCompanyId = companyId;
    }

    partial void OnSelectedCategoryChanged(AssetCategory value)
    {
        CategoryPrefix = EnumHelper.GetCategoryPrefix(value);

        OnPropertyChanged(nameof(CodeRulePreview));
    }

    partial void OnCategoryPrefixChanged(string value) => OnPropertyChanged(nameof(CodeRulePreview));
    partial void OnNextSequenceChanged(int value) => OnPropertyChanged(nameof(CodeRulePreview));
    partial void OnSelectedVendorChanged(Vendor? value) => LicenseVendor = value?.Name ?? string.Empty;
    partial void OnSelectedLicenseCostCenterChanged(CostCenterAccount? value) => LicenseCostCenter = value?.Code;
    partial void OnSelectedSoftwareLicenseChanged(SoftwareLicense? value)
    {
        OnPropertyChanged(nameof(IsEditingLicense));
        OnPropertyChanged(nameof(SaveLicenseLabel));

        if (value == null)
        {
            return;
        }

        LicenseProductName = value.ProductName;
        LicenseVendor = value.Vendor;
        SelectedVendor = Vendors.FirstOrDefault(item => string.Equals(item.Name, value.Vendor, StringComparison.OrdinalIgnoreCase));
        SeatsPurchased = value.SeatsPurchased;
        SeatsAssigned = value.SeatsAssigned;
        RenewalDate = value.RenewalDate ?? DateTime.Today.AddYears(1);
        BillingCycle = value.BillingCycle;
        CostPerCycle = value.CostPerCycle;
        LicenseCostCenter = value.CostCenter;
        SelectedLicenseCostCenter = CostCenters.FirstOrDefault(item => item.Code == value.CostCenter);
        LicenseNotes = value.Notes;
    }
    partial void OnRenewalDateChanged(DateTime? value) => OnPropertyChanged(nameof(RenewalDateValue));
    partial void OnSeatsPurchasedChanged(int value)
    {
        OnPropertyChanged(nameof(LicenseAvailableSeatsPreview));
        OnPropertyChanged(nameof(LicenseUsagePreview));
    }

    partial void OnSeatsAssignedChanged(int value)
    {
        OnPropertyChanged(nameof(LicenseAvailableSeatsPreview));
        OnPropertyChanged(nameof(LicenseUsagePreview));
    }
    partial void OnSelectedAssignmentLicenseChanged(SoftwareLicense? value) => OnPropertyChanged(nameof(SelectedLicenseAvailableSeats));
    partial void OnSelectedAssignmentEmployeeChanged(Employee? value)
    {
        OnPropertyChanged(nameof(LicenseAssignmentTargetPreview));
        SuggestAssignmentAssetFromEmployee(value);
    }
    partial void OnSelectedAssignmentAssetChanged(Asset? value) => OnPropertyChanged(nameof(LicenseAssignmentTargetPreview));
    partial void OnManualAssignmentTargetChanged(string? value) => OnPropertyChanged(nameof(LicenseAssignmentTargetPreview));
    partial void OnMaintenanceReceivedAtChanged(DateTime? value) => OnPropertyChanged(nameof(MaintenanceReceivedAtValue));
    partial void OnMaintenancePerformedAtChanged(DateTime? value) => OnPropertyChanged(nameof(MaintenancePerformedAtValue));
    partial void OnMaintenanceReturnedAtChanged(DateTime? value) => OnPropertyChanged(nameof(MaintenanceReturnedAtValue));
    partial void OnMaintenanceNextDateChanged(DateTime? value) => OnPropertyChanged(nameof(MaintenanceNextDateValue));
    partial void OnLoanDueDateChanged(DateTime? value) => OnPropertyChanged(nameof(LoanDueDateValue));
    partial void OnRenewalStartDateChanged(DateTime? value) => OnPropertyChanged(nameof(RenewalStartDateValue));
    partial void OnRenewalEndDateChanged(DateTime? value) => OnPropertyChanged(nameof(RenewalEndDateValue));
    partial void OnOffboardingExitDateChanged(DateTime? value) => OnPropertyChanged(nameof(OffboardingExitDateValue));
    partial void OnReassignmentSourceChanged(SoftwareLicenseAssignment? value)
    {
        OnPropertyChanged(nameof(IsReassigning));
        OnPropertyChanged(nameof(AssignmentActionLabel));
        OnPropertyChanged(nameof(AssignmentPanelTitle));
        OnPropertyChanged(nameof(SelectedLicenseAvailableSeats));
    }
    partial void OnActiveSectionChanged(OperationsWorkspaceSection value)
    {
        OnPropertyChanged(nameof(ShowOverviewSection));
        OnPropertyChanged(nameof(ShowCodingSection));
        OnPropertyChanged(nameof(ShowLicensingSection));
        OnPropertyChanged(nameof(ShowCodingOrLicensingWorkspace));
        OnPropertyChanged(nameof(ShowOperationsSection));
        OnPropertyChanged(nameof(ShowRenewalsSection));
        OnPropertyChanged(nameof(ShowGovernanceSection));
        OnPropertyChanged(nameof(ActiveSectionSummary));
    }

    [RelayCommand]
    public async Task LoadData()
    {
        try
        {
            IsBusy = true;

            var company = await _companyService.GetByIdAsync(_currentCompanyId).ConfigureAwait(false);
            _currentCompanyCode = string.IsNullOrWhiteSpace(company?.Code) ? "EMP" : company.Code.Trim().ToUpperInvariant();

            var rules = await _operationsService.GetCategoryRulesAsync(_currentCompanyId).ConfigureAwait(false);
            CategoryRules = new ObservableCollection<AssetCategoryRule>(rules);

            var licenses = await _operationsService.GetSoftwareLicensesAsync(_currentCompanyId).ConfigureAwait(false);
            SoftwareLicenses = new ObservableCollection<SoftwareLicense>(licenses);

            var vendors = await _budgetService.GetVendorsAsync(_currentCompanyId).ConfigureAwait(false);
            Vendors = new ObservableCollection<Vendor>(vendors);

            var costCenters = await _budgetService.GetCostCentersAsync(_currentCompanyId).ConfigureAwait(false);
            CostCenters = new ObservableCollection<CostCenterAccount>(costCenters);

            var employees = await _operationsService.GetCompanyEmployeesAsync(_currentCompanyId).ConfigureAwait(false);
            Employees = new ObservableCollection<Employee>(employees);

            var assets = await _operationsService.GetCompanyAssetsAsync(_currentCompanyId).ConfigureAwait(false);
            Assets = new ObservableCollection<Asset>(assets);

            var accessAccounts = await _operationsService.GetAccessAccountsAsync(_currentCompanyId).ConfigureAwait(false);
            AccessAccounts = new ObservableCollection<AccessAccount>(accessAccounts);

            var licenseAssignments = await _operationsService.GetSoftwareLicenseAssignmentsAsync(_currentCompanyId).ConfigureAwait(false);
            SoftwareLicenseAssignments = new ObservableCollection<SoftwareLicenseAssignment>(licenseAssignments);

            var assignments = await _operationsService.GetRecentAssignmentsAsync(_currentCompanyId).ConfigureAwait(false);
            RecentAssignments = new ObservableCollection<AssetAssignment>(assignments);

            var maintenance = await _operationsService.GetRecentMaintenanceRecordsAsync(_currentCompanyId).ConfigureAwait(false);
            RecentMaintenanceRecords = new ObservableCollection<MaintenanceRecord>(maintenance);

            var documents = await _operationsService.GetRecentDocumentsAsync(_currentCompanyId).ConfigureAwait(false);
            RecentDocuments = new ObservableCollection<AssetDocument>(documents);

            var renewals = await _operationsService.GetContractRenewalsAsync(_currentCompanyId).ConfigureAwait(false);
            ContractRenewals = new ObservableCollection<ContractRenewal>(renewals);

            var financialInsights = await _operationsService.GetAssetFinancialInsightsAsync(_currentCompanyId).ConfigureAwait(false);
            AssetFinancialInsights = new ObservableCollection<AssetFinancialInsight>(financialInsights);

            var offboardings = await _operationsService.GetEmployeeOffboardingsAsync(_currentCompanyId).ConfigureAwait(false);
            EmployeeOffboardings = new ObservableCollection<EmployeeOffboarding>(offboardings);

            var audit = await _operationsService.GetRecentAuditEntriesAsync(_currentCompanyId).ConfigureAwait(false);
            RecentAuditEntries = new ObservableCollection<AuditLogEntry>(audit);

            ConfiguredCategoriesCount = CategoryRules.Count(r => r.IsActive);
            TotalLicenses = SoftwareLicenses.Count;
            ExpiringLicensesCount = SoftwareLicenses.Count(l => l.RenewalDate.HasValue && l.RenewalDate.Value.Date <= DateTime.Today.AddDays(45));
            TotalDocuments = RecentDocuments.Count;
            OpenAssignments = RecentAssignments.Count(a => !a.ReturnedAt.HasValue);
            TotalLicenseAssignments = SoftwareLicenseAssignments.Where(a => a.IsActive).Sum(a => a.Quantity);
            CriticalAuditItems = RecentAuditEntries.Count(a => string.Equals(a.Severity, "Alta", StringComparison.OrdinalIgnoreCase));
            MaintenanceOpenCount = RecentMaintenanceRecords.Count(m => m.Status != MaintenanceStatus.Completed);
            ActiveLoansCount = RecentAssignments.Count(a => a.Kind == AssignmentKind.TemporaryLoan && !a.ReturnedAt.HasValue);
            RenewalsDueSoonCount = ContractRenewals.Count(r => r.IsDueSoon);
            OffboardingOpenCount = EmployeeOffboardings.Count(o => !o.IsCompleted);
            ReplacementReviewCount = AssetFinancialInsights.Count(i => i.NeedsReplacementReview);
            OnPropertyChanged(nameof(CodeRulePreview));
            StatusMessage = "Datos operacionales cargados.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error operacional", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public void ChangeSection(string? sectionKey)
    {
        ActiveSection = sectionKey?.ToLowerInvariant() switch
        {
            "codigos" => OperationsWorkspaceSection.Coding,
            "licencias" => OperationsWorkspaceSection.Licensing,
            "operacion" => OperationsWorkspaceSection.Operations,
            "renovaciones" => OperationsWorkspaceSection.Renewals,
            "gobierno" => OperationsWorkspaceSection.Governance,
            _ => OperationsWorkspaceSection.Overview
        };
    }

    [RelayCommand]
    public async Task SaveCategoryRule()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(CategoryPrefix))
            {
                await _dialogService.ShowErrorAsync("Validación", "El prefijo de la categoría es obligatorio.").ConfigureAwait(false);
                return;
            }

            await _operationsService.SaveCategoryRuleAsync(new AssetCategoryRule
            {
                CompanyId = _currentCompanyId,
                Category = SelectedCategory,
                Prefix = CategoryPrefix.Trim().ToUpperInvariant(),
                NextSequence = NextSequence <= 0 ? 1 : NextSequence,
                IsActive = true
            }).ConfigureAwait(false);

            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error al guardar", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task AddSoftwareLicense()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(LicenseProductName) || string.IsNullOrWhiteSpace(LicenseVendor))
            {
                await _dialogService.ShowErrorAsync("Validación", "El producto y el proveedor son obligatorios.").ConfigureAwait(false);
                return;
            }

            if (SeatsAssigned > SeatsPurchased)
            {
                await _dialogService.ShowErrorAsync("Validacion", "Las licencias en uso no pueden ser mayores que las licencias totales.").ConfigureAwait(false);
                return;
            }

            var license = new SoftwareLicense
            {
                Id = SelectedSoftwareLicense?.Id ?? 0,
                CompanyId = _currentCompanyId,
                ProductName = LicenseProductName.Trim(),
                Vendor = LicenseVendor.Trim(),
                SeatsPurchased = SeatsPurchased <= 0 ? 1 : SeatsPurchased,
                SeatsAssigned = Math.Max(0, SeatsAssigned),
                RenewalDate = RenewalDate,
                BillingCycle = BillingCycle,
                CostPerCycle = CostPerCycle,
                AnnualCost = BillingCycle switch
                {
                    BillingCycle.Monthly => CostPerCycle * 12,
                    BillingCycle.OneTime => CostPerCycle,
                    _ => CostPerCycle
                },
                CostCenter = LicenseCostCenter?.Trim(),
                Notes = LicenseNotes?.Trim()
            };

            var isEditing = SelectedSoftwareLicense != null;
            if (isEditing)
            {
                await _operationsService.UpdateSoftwareLicenseAsync(license).ConfigureAwait(false);
            }
            else
            {
                await _operationsService.AddSoftwareLicenseAsync(license).ConfigureAwait(false);
            }

            ResetLicenseForm();

            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
            await _dialogService.ShowMessageAsync(
                isEditing ? "Licencia actualizada" : "Licencia registrada",
                isEditing
                    ? "La licencia se actualizo correctamente."
                    : "La licencia fue registrada correctamente.").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error de licencias", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task AssignSoftwareLicense()
    {
        try
        {
            if (SelectedAssignmentLicense == null)
            {
                await _dialogService.ShowErrorAsync("Validacion", "Selecciona la licencia que quieres asignar.").ConfigureAwait(false);
                return;
            }

            if (AssignmentQuantity <= 0)
            {
                await _dialogService.ShowErrorAsync("Validacion", "La cantidad a asignar debe ser mayor que cero.").ConfigureAwait(false);
                return;
            }

            if (SelectedAssignmentEmployee == null && SelectedAssignmentAsset == null && string.IsNullOrWhiteSpace(ManualAssignmentTarget))
            {
                await _dialogService.ShowErrorAsync("Validacion", "Indica una persona, un equipo o una referencia manual.").ConfigureAwait(false);
                return;
            }

            var assignment = new SoftwareLicenseAssignment
            {
                CompanyId = _currentCompanyId,
                SoftwareLicenseId = SelectedAssignmentLicense.Id,
                EmployeeId = SelectedAssignmentEmployee?.Id,
                AssetId = SelectedAssignmentAsset?.Id,
                AssignedToName = ManualAssignmentTarget?.Trim() ?? string.Empty,
                Quantity = AssignmentQuantity,
                AssignedAt = DateTime.UtcNow,
                Notes = AssignmentNotes?.Trim(),
                IsActive = true
            };

            if (ReassignmentSource != null)
            {
                await _operationsService.ReassignSoftwareLicenseAsync(ReassignmentSource.Id, assignment).ConfigureAwait(false);
            }
            else
            {
                await _operationsService.AssignSoftwareLicenseAsync(assignment).ConfigureAwait(false);
            }

            ResetAssignmentForm();

            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
            await _dialogService.ShowMessageAsync("Asignacion guardada", "La licencia quedo ligada correctamente sin duplicar filas activas del mismo destino.").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Asignacion de licencias", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task AddMaintenanceRecord()
    {
        try
        {
            if (SelectedMaintenanceAsset == null)
            {
                await _dialogService.ShowErrorAsync("Mantencion", "Selecciona un activo para registrar la mantencion.").ConfigureAwait(false);
                return;
            }

            if (string.IsNullOrWhiteSpace(MaintenanceDescription))
            {
                await _dialogService.ShowErrorAsync("Mantencion", "Describe la mantencion realizada o en curso.").ConfigureAwait(false);
                return;
            }

            await _operationsService.AddMaintenanceRecordAsync(new MaintenanceRecord
            {
                AssetId = SelectedMaintenanceAsset.Id,
                MaintenanceType = MaintenanceType,
                Status = MaintenanceStatus,
                Description = MaintenanceDescription.Trim(),
                PerformedBy = string.IsNullOrWhiteSpace(MaintenancePerformedBy) ? "Area TI" : MaintenancePerformedBy.Trim(),
                VendorName = MaintenanceVendorName?.Trim(),
                TicketNumber = MaintenanceTicketNumber?.Trim(),
                Diagnosis = MaintenanceDiagnosis?.Trim(),
                ReceivedAt = MaintenanceReceivedAt,
                PerformedAt = MaintenancePerformedAt ?? DateTime.UtcNow,
                ReturnedAt = MaintenanceReturnedAt,
                Cost = MaintenanceCost,
                NextMaintenanceDate = MaintenanceNextDate,
                Notes = MaintenanceNotes?.Trim()
            }).ConfigureAwait(false);

            ResetMaintenanceForm();
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Mantencion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task RegisterTemporaryLoan()
    {
        try
        {
            if (SelectedLoanAsset == null)
            {
                await _dialogService.ShowErrorAsync("Prestamo", "Selecciona el activo a prestar.").ConfigureAwait(false);
                return;
            }

            var targetName = SelectedLoanEmployee?.FullName ?? LoanResponsibleName?.Trim();
            if (string.IsNullOrWhiteSpace(targetName))
            {
                await _dialogService.ShowErrorAsync("Prestamo", "Indica a quien se presta el activo.").ConfigureAwait(false);
                return;
            }

            await _operationsService.RecordTemporaryLoanAsync(new AssetAssignment
            {
                AssetId = SelectedLoanAsset.Id,
                CompanyId = _currentCompanyId,
                EmployeeId = SelectedLoanEmployee?.Id,
                DepartmentId = SelectedLoanEmployee?.DepartmentId,
                AssignedToName = targetName,
                LocationAtAssignment = SelectedLoanAsset.Location,
                AssignedAt = DateTime.UtcNow,
                ExpectedReturnAt = LoanDueDate,
                Notes = LoanNotes?.Trim(),
                Kind = AssignmentKind.TemporaryLoan
            }).ConfigureAwait(false);

            ResetLoanForm();
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Prestamo", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task ReturnLoan(AssetAssignment? assignment)
    {
        assignment ??= SelectedLoanAssignment;
        if (assignment == null)
        {
            await _dialogService.ShowErrorAsync("Prestamo", "Selecciona un prestamo activo para registrar la devolucion.").ConfigureAwait(false);
            return;
        }

        await _operationsService.ReturnAssetAssignmentAsync(assignment.Id, "Devolucion registrada desde centro operacional").ConfigureAwait(false);
        await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
    }

    [RelayCommand]
    public async Task RetireAsset()
    {
        try
        {
            if (SelectedRetireAsset == null)
            {
                await _dialogService.ShowErrorAsync("Baja", "Selecciona el activo que pasara a baja.").ConfigureAwait(false);
                return;
            }

            if (string.IsNullOrWhiteSpace(RetireReason))
            {
                await _dialogService.ShowErrorAsync("Baja", "Indica el motivo de la baja o descarte.").ConfigureAwait(false);
                return;
            }

            var confirm = await _dialogService.ShowConfirmAsync(
                "Dar de baja activo",
                $"Se marcara {SelectedRetireAsset.InternalCode} como baja definitiva.").ConfigureAwait(false);

            if (!confirm)
            {
                return;
            }

            await _operationsService.RetireAssetAsync(SelectedRetireAsset.Id, RetireReason.Trim()).ConfigureAwait(false);
            SelectedRetireAsset = null;
            RetireReason = string.Empty;
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Baja", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task AddContractRenewal()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(RenewalName))
            {
                await _dialogService.ShowErrorAsync("Renovacion", "Indica el nombre del contrato, dominio, garantia o certificado.").ConfigureAwait(false);
                return;
            }

            await _operationsService.AddContractRenewalAsync(new ContractRenewal
            {
                CompanyId = _currentCompanyId,
                AssetId = SelectedRenewalAsset?.Id,
                Kind = RenewalKind,
                Name = RenewalName.Trim(),
                VendorName = RenewalVendorName?.Trim(),
                ReferenceCode = RenewalReferenceCode?.Trim(),
                StartDate = RenewalStartDate,
                EndDate = RenewalEndDate ?? DateTime.Today.AddYears(1),
                AlertDays = RenewalAlertDays <= 0 ? 30 : RenewalAlertDays,
                AnnualCost = RenewalAnnualCost,
                Notes = RenewalNotes?.Trim(),
                IsActive = true
            }).ConfigureAwait(false);

            ResetRenewalForm();
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Renovacion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task RegisterEmployeeOffboarding()
    {
        try
        {
            if (SelectedOffboardingEmployee == null)
            {
                await _dialogService.ShowErrorAsync("Offboarding", "Selecciona primero al colaborador que deja la empresa.").ConfigureAwait(false);
                return;
            }

            await _operationsService.RegisterEmployeeOffboardingAsync(new EmployeeOffboarding
            {
                CompanyId = _currentCompanyId,
                EmployeeId = SelectedOffboardingEmployee.Id,
                PlannedExitDate = OffboardingExitDate ?? DateTime.Today,
                ReturnedLaptop = OffboardingReturnedLaptop,
                ReturnedPhone = OffboardingReturnedPhone,
                RecoveredOtherAssets = OffboardingRecoveredOtherAssets,
                ClosedAccounts = OffboardingClosedAccounts,
                ReleasedLicenses = OffboardingReleasedLicenses,
                Notes = OffboardingNotes?.Trim()
            }).ConfigureAwait(false);

            ResetOffboardingForm();
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Offboarding", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task ReleaseLicenseAssignment(SoftwareLicenseAssignment? assignment)
    {
        assignment ??= SelectedLicenseAssignment;
        if (assignment == null)
        {
            await _dialogService.ShowErrorAsync("Liberacion", "Selecciona primero una asignacion activa.").ConfigureAwait(false);
            return;
        }

        if (!assignment.IsActive)
        {
            await _dialogService.ShowMessageAsync("Liberacion", "La asignacion seleccionada ya estaba liberada.").ConfigureAwait(false);
            return;
        }

        var confirm = await _dialogService.ShowConfirmAsync(
            "Liberar licencia",
            $"Se liberara {assignment.Quantity} asiento(s) de {assignment.SoftwareLicense.ProductName} asignados a {assignment.TargetSummary}.")
            .ConfigureAwait(false);

        if (!confirm)
        {
            return;
        }

        await _operationsService.ReleaseSoftwareLicenseAssignmentAsync(assignment.Id, "Liberacion manual desde centro operacional").ConfigureAwait(false);
        if (ReassignmentSource?.Id == assignment.Id)
        {
            ResetAssignmentForm();
        }

        await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
    }

    [RelayCommand]
    public Task PrepareReassignment(SoftwareLicenseAssignment? assignment)
    {
        assignment ??= SelectedLicenseAssignment;
        if (assignment == null || !assignment.IsActive)
        {
            return Task.CompletedTask;
        }

        ReassignmentSource = assignment;
        SelectedAssignmentLicense = SoftwareLicenses.FirstOrDefault(l => l.Id == assignment.SoftwareLicenseId);
        SelectedAssignmentEmployee = null;
        SelectedAssignmentAsset = null;
        ManualAssignmentTarget = null;
        AssignmentQuantity = assignment.Quantity;
        AssignmentNotes = $"Reasignacion desde {assignment.TargetSummary}";
        StatusMessage = $"Preparando reasignacion de {assignment.SoftwareLicense.ProductName} desde {assignment.TargetSummary}.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    public void CancelReassignment()
    {
        ResetAssignmentForm();
        StatusMessage = "Reasignacion cancelada.";
    }

    [RelayCommand]
    public void EditSoftwareLicense(SoftwareLicense? license)
    {
        SelectedSoftwareLicense = license;
        StatusMessage = license == null
            ? "Edicion de licencia cancelada."
            : $"Editando licencia: {license.ProductName}.";
    }

    [RelayCommand]
    public void CancelLicenseEdit()
    {
        ResetLicenseForm();
        StatusMessage = "Edicion de licencia cancelada.";
    }

    private void ResetAssignmentForm()
    {
        SelectedAssignmentLicense = null;
        SelectedLicenseAssignment = null;
        SelectedAssignmentEmployee = null;
        SelectedAssignmentAsset = null;
        ManualAssignmentTarget = null;
        AssignmentQuantity = 1;
        AssignmentNotes = null;
        ReassignmentSource = null;
    }

    private void ResetLicenseForm()
    {
        SelectedSoftwareLicense = null;
        LicenseProductName = string.Empty;
        LicenseVendor = string.Empty;
        SelectedVendor = null;
        SeatsPurchased = 1;
        SeatsAssigned = 0;
        RenewalDate = DateTime.Today.AddYears(1);
        BillingCycle = BillingCycle.Annual;
        CostPerCycle = 0;
        LicenseCostCenter = null;
        SelectedLicenseCostCenter = null;
        LicenseNotes = null;
        OnPropertyChanged(nameof(IsEditingLicense));
        OnPropertyChanged(nameof(SaveLicenseLabel));
    }

    private void ResetMaintenanceForm()
    {
        SelectedMaintenanceAsset = null;
        MaintenanceType = MaintenanceType.Preventive;
        MaintenanceStatus = MaintenanceStatus.InProgress;
        MaintenanceDescription = string.Empty;
        MaintenancePerformedBy = "Area TI";
        MaintenanceVendorName = null;
        MaintenanceTicketNumber = null;
        MaintenanceDiagnosis = null;
        MaintenanceCost = null;
        MaintenanceReceivedAt = DateTime.Today;
        MaintenancePerformedAt = DateTime.Today;
        MaintenanceReturnedAt = null;
        MaintenanceNextDate = DateTime.Today.AddMonths(3);
        MaintenanceNotes = null;
    }

    private void ResetLoanForm()
    {
        SelectedLoanAsset = null;
        SelectedLoanEmployee = null;
        LoanResponsibleName = null;
        LoanDueDate = DateTime.Today.AddDays(7);
        LoanNotes = null;
        SelectedLoanAssignment = null;
    }

    private void ResetRenewalForm()
    {
        SelectedRenewalAsset = null;
        RenewalKind = RenewalKind.Warranty;
        RenewalName = string.Empty;
        RenewalVendorName = null;
        RenewalReferenceCode = null;
        RenewalStartDate = DateTime.Today;
        RenewalEndDate = DateTime.Today.AddYears(1);
        RenewalAlertDays = 30;
        RenewalAnnualCost = null;
        RenewalNotes = null;
    }

    private void ResetOffboardingForm()
    {
        SelectedOffboardingEmployee = null;
        OffboardingExitDate = DateTime.Today.AddDays(7);
        OffboardingReturnedLaptop = true;
        OffboardingReturnedPhone = false;
        OffboardingRecoveredOtherAssets = true;
        OffboardingClosedAccounts = true;
        OffboardingReleasedLicenses = true;
        OffboardingNotes = null;
    }

    private void SuggestAssignmentAssetFromEmployee(Employee? employee)
    {
        if (employee == null || SelectedAssignmentAsset != null)
        {
            return;
        }

        var accountSuggestedAsset = AccessAccounts
            .Where(item => item.IsEnabled && item.EmployeeId == employee.Id && item.AssetId.HasValue)
            .OrderByDescending(item => item.UsageMode == AccessUsageMode.ShiftShared)
            .ThenByDescending(item => item.UsageMode == AccessUsageMode.SharedDevice)
            .Select(item => Assets.FirstOrDefault(asset => asset.Id == item.AssetId))
            .FirstOrDefault(asset => asset != null);

        if (accountSuggestedAsset != null)
        {
            SelectedAssignmentAsset = accountSuggestedAsset;
            StatusMessage = $"Se sugirio el equipo {accountSuggestedAsset.DisplayLabel} segun cuentas/accesos relacionados.";
            return;
        }

        var directAsset = Assets.FirstOrDefault(asset => asset.AssignedEmployeeId == employee.Id && asset.Status != AssetStatus.Retired);
        if (directAsset != null)
        {
            SelectedAssignmentAsset = directAsset;
            StatusMessage = $"Se sugirio el equipo {directAsset.DisplayLabel} segun la asignacion actual del colaborador.";
        }
    }
}
