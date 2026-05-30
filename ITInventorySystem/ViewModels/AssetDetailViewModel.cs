using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Helpers;
using ITInventorySystem.Models;
using ITInventorySystem.Repositories.Interfaces;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public partial class AssetDetailViewModel : BaseViewModel
{
    private readonly IAssetService _assetService;
    private readonly IDialogService _dialogService;
    private readonly IOperationsService _operationsService;
    private readonly ILabelPrintService _labelPrintService;
    private readonly IFileLauncherService _fileLauncherService;
    private readonly ICompanyService _companyService;
    private readonly IBudgetService _budgetService;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ISiteRepository _siteRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private int _currentCompanyId;
    private string _currentCompanyCode = "EMP";
    private Asset? _originalAsset;
    private int? _originalAssignedEmployeeId;
    private int? _originalDepartmentId;
    private string? _originalLocation;
    private int? _originalSiteId;

    public event EventHandler? AssetSaved;
    public event EventHandler? EditCancelled;

    [ObservableProperty] private int id;
    [ObservableProperty] private string internalCode = string.Empty;
    [ObservableProperty] private string assetName = string.Empty;
    [ObservableProperty] private string? brand;
    [ObservableProperty] private string? assetModel;
    [ObservableProperty] private string? vendorName;
    [ObservableProperty] private string? serialNumber;
    [ObservableProperty] private string? specifications;
    [ObservableProperty] private AssetCategory category = AssetCategory.Other;
    [ObservableProperty] private AssetStatus status = AssetStatus.Active;
    [ObservableProperty] private string? location;
    [ObservableProperty] private string? costCenter;
    [ObservableProperty] private decimal? acquisitionCost;
    [ObservableProperty] private DateTime? purchaseDate;
    [ObservableProperty] private DateTime? warrantyExpiration;
    [ObservableProperty] private string? notes;
    [ObservableProperty] private Site? selectedSite;
    [ObservableProperty] private Department? selectedDepartment;
    [ObservableProperty] private Employee? selectedEmployee;
    [ObservableProperty] private bool isNewAsset;
    [ObservableProperty] private string newSiteName = string.Empty;
    [ObservableProperty] private string newDepartmentName = string.Empty;
    [ObservableProperty] private string newResponsibleName = string.Empty;
    [ObservableProperty] private string? newResponsibleEmail;

    [ObservableProperty] private ObservableCollection<MaintenanceRecord> maintenanceRecords = [];
    [ObservableProperty] private ObservableCollection<AssetAssignment> assignmentHistory = [];
    [ObservableProperty] private ObservableCollection<AssetDocument> documents = [];
    [ObservableProperty] private AssetDocument? selectedDocument;
    [ObservableProperty] private ObservableCollection<Site> sites = [];
    [ObservableProperty] private ObservableCollection<Department> departments = [];
    [ObservableProperty] private ObservableCollection<Employee> employees = [];
    [ObservableProperty] private ObservableCollection<CostCenterAccount> costCenters = [];
    [ObservableProperty] private CostCenterAccount? selectedCostCenter;
    [ObservableProperty] private ObservableCollection<AccessAccount> relatedAccessAccounts = [];

    public string DisplayInternalCode =>
        string.IsNullOrWhiteSpace(InternalCode)
            ? PreviewInternalCode
            : InternalCode;

    public string PreviewInternalCode => $"{_currentCompanyCode}-{GetCategoryPrefix(Category)}-00001";
    public DateTime PurchaseDateValue
    {
        get => PurchaseDate ?? DateTime.Today;
        set => PurchaseDate = value;
    }

    public DateTime WarrantyExpirationValue
    {
        get => WarrantyExpiration ?? DateTime.Today;
        set => WarrantyExpiration = value;
    }
    public string CurrentAssignmentSummary =>
        SelectedEmployee != null
            ? $"{SelectedEmployee.FullName} ({SelectedDepartment?.Name ?? "Sin area"})"
            : SelectedDepartment != null
                ? $"Asignado por area: {SelectedDepartment.Name}"
                : "Sin asignacion directa";

    public int RelatedAccessAccountsCount => RelatedAccessAccounts.Count;

    public int RelatedAccessEmployeesCount =>
        RelatedAccessAccounts
            .Where(item => item.EmployeeId.HasValue)
            .Select(item => item.EmployeeId!.Value)
            .Distinct()
            .Count();

    public int RelatedAccessLicensesCount =>
        RelatedAccessAccounts
            .Where(item => item.SoftwareLicenseId.HasValue)
            .Select(item => item.SoftwareLicenseId!.Value)
            .Distinct()
            .Count();

    public string AssetUsageModeSummary
    {
        get
        {
            if (RelatedAccessAccounts.Any(item => item.UsageMode == AccessUsageMode.ShiftShared))
            {
                return "Compartido por contraturno";
            }

            if (RelatedAccessAccounts.Any(item => item.UsageMode == AccessUsageMode.SharedDevice))
            {
                return "Equipo compartido";
            }

            if (RelatedAccessAccounts.Any(item => item.UsageMode == AccessUsageMode.DepartmentShared))
            {
                return "Uso compartido por area";
            }

            if (RelatedAccessAccounts.Any(item => item.EmployeeId.HasValue))
            {
                return RelatedAccessEmployeesCount > 1 ? "Asignado a multiples personas" : "Uso individual";
            }

            return "Sin uso compartido detectado";
        }
    }

    public string RelatedEmployeesSummary
    {
        get
        {
            var employeeNames = RelatedAccessAccounts
                .Where(item => item.Employee != null)
                .Select(item => item.Employee!.FullName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return employeeNames.Count switch
            {
                0 => "Sin personas ligadas por cuentas.",
                1 => employeeNames[0],
                <= 3 => string.Join(", ", employeeNames),
                _ => $"{string.Join(", ", employeeNames.Take(3))} y {employeeNames.Count - 3} mas"
            };
        }
    }

    public string RelatedLicensesSummary
    {
        get
        {
            var licenseNames = RelatedAccessAccounts
                .Where(item => item.SoftwareLicense != null)
                .Select(item => item.SoftwareLicense!.ProductName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return licenseNames.Count switch
            {
                0 => "Sin licencias ligadas desde cuentas.",
                1 => licenseNames[0],
                <= 3 => string.Join(", ", licenseNames),
                _ => $"{string.Join(", ", licenseNames.Take(3))} y {licenseNames.Count - 3} mas"
            };
        }
    }

    public string SharedUseOperationalSummary
    {
        get
        {
            if (RelatedAccessAccountsCount == 0)
            {
                return "Este activo aun no tiene cuentas o accesos registrados.";
            }

            return $"Modalidad {AssetUsageModeSummary.ToLowerInvariant()}: {RelatedAccessAccountsCount} cuenta(s), {RelatedAccessEmployeesCount} persona(s) y {RelatedAccessLicensesCount} licencia(s) ligadas.";
        }
    }

    public string RelatedAccessAccountsSummary =>
        RelatedAccessAccounts.Count == 0
            ? "Sin cuentas ligadas a este equipo."
            : $"{RelatedAccessAccounts.Count} cuenta(s) o acceso(s) asociados al activo.";

    public AssetDetailViewModel(
        IAssetService assetService,
        IDialogService dialogService,
        IOperationsService operationsService,
        ILabelPrintService labelPrintService,
        IFileLauncherService fileLauncherService,
        ICompanyService companyService,
        IBudgetService budgetService,
        IDepartmentRepository departmentRepository,
        ISiteRepository siteRepository,
        IEmployeeRepository employeeRepository)
    {
        _assetService = assetService;
        _dialogService = dialogService;
        _operationsService = operationsService;
        _labelPrintService = labelPrintService;
        _fileLauncherService = fileLauncherService;
        _companyService = companyService;
        _budgetService = budgetService;
        _departmentRepository = departmentRepository;
        _siteRepository = siteRepository;
        _employeeRepository = employeeRepository;
        Title = "Ficha del activo";
    }

    partial void OnInternalCodeChanged(string value) => OnPropertyChanged(nameof(DisplayInternalCode));
    partial void OnIsNewAssetChanged(bool value) => OnPropertyChanged(nameof(DisplayInternalCode));
    partial void OnPurchaseDateChanged(DateTime? value) => OnPropertyChanged(nameof(PurchaseDateValue));
    partial void OnWarrantyExpirationChanged(DateTime? value) => OnPropertyChanged(nameof(WarrantyExpirationValue));
    partial void OnSelectedDepartmentChanged(Department? value) => OnPropertyChanged(nameof(CurrentAssignmentSummary));
    partial void OnSelectedEmployeeChanged(Employee? value) => OnPropertyChanged(nameof(CurrentAssignmentSummary));
    partial void OnRelatedAccessAccountsChanged(ObservableCollection<AccessAccount> value) => NotifyRelatedAccessSummariesChanged();
    partial void OnCategoryChanged(AssetCategory value)
    {
        OnPropertyChanged(nameof(PreviewInternalCode));
        OnPropertyChanged(nameof(DisplayInternalCode));
    }

    partial void OnSelectedCostCenterChanged(CostCenterAccount? value)
    {
        CostCenter = value?.Code;
    }

    public void SetCurrentCompany(int companyId)
    {
        _currentCompanyId = companyId;
    }

    public async Task LoadForNewAsync(int companyId)
    {
        _currentCompanyId = companyId;
        await LoadCompanyContextAsync().ConfigureAwait(false);
        ResetForm();
        await LoadLookupsAsync().ConfigureAwait(false);
        IsNewAsset = true;
        Title = "Nuevo activo";
        StatusMessage = "El codigo interno se generara automaticamente al guardar.";
        OnPropertyChanged(nameof(DisplayInternalCode));
    }

    public async Task LoadForEditAsync(int assetId)
    {
        var asset = await _assetService.GetByIdAsync(assetId).ConfigureAwait(false);
        if (asset == null)
        {
            await _dialogService.ShowErrorAsync("No encontrado", "No se pudo cargar el activo seleccionado.").ConfigureAwait(false);
            return;
        }

        _originalAsset = asset;
        IsNewAsset = false;
        Title = $"Editar activo - {asset.InternalCode}";
        _currentCompanyId = asset.CompanyId;
        await LoadCompanyContextAsync().ConfigureAwait(false);

        Id = asset.Id;
        InternalCode = asset.InternalCode;
        AssetName = asset.Name;
        Brand = asset.Brand;
        AssetModel = asset.Model;
        VendorName = asset.VendorName;
        SerialNumber = asset.SerialNumber;
        Specifications = asset.Specifications;
        Category = asset.Category;
        Status = asset.Status;
        Location = asset.Location;
        CostCenter = asset.CostCenter;
        AcquisitionCost = asset.AcquisitionCost;
        PurchaseDate = asset.PurchaseDate;
        WarrantyExpiration = asset.WarrantyExpiration;
        Notes = asset.Notes;
        _originalSiteId = asset.SiteId;
        _originalAssignedEmployeeId = asset.AssignedEmployeeId;
        _originalDepartmentId = asset.DepartmentId;
        _originalLocation = asset.Location;

        await LoadLookupsAsync().ConfigureAwait(false);
        EnsureLegacyCostCenterOption(asset.CostCenter);
        SelectedSite = Sites.FirstOrDefault(s => s.Id == asset.SiteId);
        SelectedDepartment = Departments.FirstOrDefault(d => d.Id == asset.DepartmentId);
        SelectedEmployee = Employees.FirstOrDefault(e => e.Id == asset.AssignedEmployeeId);
        SelectedCostCenter = CostCenters.FirstOrDefault(c => MatchesCostCenter(c, asset.CostCenter));

        MaintenanceRecords = new ObservableCollection<MaintenanceRecord>(asset.MaintenanceRecords.OrderByDescending(m => m.PerformedAt));
        AssignmentHistory = new ObservableCollection<AssetAssignment>(
            await _operationsService.GetAssetAssignmentsAsync(asset.Id).ConfigureAwait(false));
        Documents = new ObservableCollection<AssetDocument>(
            await _operationsService.GetAssetDocumentsAsync(asset.Id).ConfigureAwait(false));
        RelatedAccessAccounts = new ObservableCollection<AccessAccount>(
            (await _operationsService.GetAccessAccountsAsync(_currentCompanyId).ConfigureAwait(false))
            .Where(item => item.AssetId == asset.Id));

        StatusMessage = string.Empty;
        OnPropertyChanged(nameof(DisplayInternalCode));
        OnPropertyChanged(nameof(CurrentAssignmentSummary));
        NotifyRelatedAccessSummariesChanged();
    }

    [RelayCommand]
    public async Task Save()
    {
        if (string.IsNullOrWhiteSpace(AssetName))
        {
            await _dialogService.ShowErrorAsync("Validacion", "El nombre del activo es obligatorio.").ConfigureAwait(false);
            return;
        }

        try
        {
            IsBusy = true;

            var assignmentChanged = _originalAssignedEmployeeId != SelectedEmployee?.Id ||
                                    _originalDepartmentId != SelectedDepartment?.Id ||
                                    !string.Equals(_originalLocation, Location, StringComparison.Ordinal);

            Asset persistedAsset;

            if (IsNewAsset)
            {
                persistedAsset = new Asset
                {
                    InternalCode = string.Empty,
                    Name = AssetName.Trim(),
                    Brand = Brand?.Trim(),
                    Model = AssetModel?.Trim(),
                    VendorName = VendorName?.Trim(),
                    SerialNumber = SerialNumber?.Trim(),
                    Specifications = Specifications?.Trim(),
                    Category = Category,
                    Status = Status,
                    SiteId = SelectedSite?.Id,
                    Location = Location?.Trim(),
                    CostCenter = SelectedCostCenter?.Code?.Trim(),
                    AcquisitionCost = AcquisitionCost,
                    PurchaseDate = PurchaseDate,
                    WarrantyExpiration = WarrantyExpiration,
                    Notes = Notes?.Trim(),
                    CompanyId = _currentCompanyId,
                    DepartmentId = SelectedDepartment?.Id,
                    AssignedEmployeeId = SelectedEmployee?.Id,
                    Company = null!
                };

                persistedAsset = await _assetService.AddAsync(persistedAsset).ConfigureAwait(false);
                StatusMessage = "Activo creado correctamente.";
            }
            else if (_originalAsset != null)
            {
                _originalAsset.Name = AssetName.Trim();
                _originalAsset.Brand = Brand?.Trim();
                _originalAsset.Model = AssetModel?.Trim();
                _originalAsset.VendorName = VendorName?.Trim();
                _originalAsset.SerialNumber = SerialNumber?.Trim();
                _originalAsset.Specifications = Specifications?.Trim();
                _originalAsset.Category = Category;
                _originalAsset.Status = Status;
                _originalAsset.SiteId = SelectedSite?.Id;
                _originalAsset.Location = Location?.Trim();
                _originalAsset.CostCenter = SelectedCostCenter?.Code?.Trim();
                _originalAsset.AcquisitionCost = AcquisitionCost;
                _originalAsset.PurchaseDate = PurchaseDate;
                _originalAsset.WarrantyExpiration = WarrantyExpiration;
                _originalAsset.Notes = Notes?.Trim();
                _originalAsset.DepartmentId = SelectedDepartment?.Id;
                _originalAsset.AssignedEmployeeId = SelectedEmployee?.Id;

                persistedAsset = await _assetService.UpdateAsync(_originalAsset).ConfigureAwait(false);
                StatusMessage = "Activo actualizado correctamente.";
            }
            else
            {
                return;
            }

            Id = persistedAsset.Id;
            InternalCode = persistedAsset.InternalCode;
            _originalAsset = persistedAsset;

            if (SelectedEmployee != null && (IsNewAsset || assignmentChanged))
            {
                await _operationsService.RecordAssignmentAsync(new AssetAssignment
                {
                    AssetId = persistedAsset.Id,
                    CompanyId = _currentCompanyId,
                    EmployeeId = SelectedEmployee.Id,
                    DepartmentId = SelectedDepartment?.Id,
                    AssignedToName = SelectedEmployee.FullName,
                    LocationAtAssignment = Location?.Trim(),
                    AssignedAt = DateTime.UtcNow,
                    Notes = "Registro automatico desde la ficha del activo"
                }).ConfigureAwait(false);
            }

            IsNewAsset = false;
            _originalAssignedEmployeeId = SelectedEmployee?.Id;
            _originalDepartmentId = SelectedDepartment?.Id;
            _originalSiteId = SelectedSite?.Id;
            _originalLocation = Location;
            AssignmentHistory = new ObservableCollection<AssetAssignment>(
                await _operationsService.GetAssetAssignmentsAsync(persistedAsset.Id).ConfigureAwait(false));

            AssetSaved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error al guardar", $"No se pudo guardar el activo:\n{ex.Message}").ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public void Cancel()
    {
        ResetForm();
        EditCancelled?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    public async Task CreateDepartment()
    {
        if (string.IsNullOrWhiteSpace(NewDepartmentName))
        {
            await _dialogService.ShowErrorAsync("Validacion", "Escribe el nombre del area antes de crearla.").ConfigureAwait(false);
            return;
        }

        var normalizedName = NewDepartmentName.Trim();
        var existing = await _departmentRepository.GetByNameAsync(normalizedName, _currentCompanyId).ConfigureAwait(false);
        if (existing != null)
        {
            await LoadLookupsAsync().ConfigureAwait(false);
            SelectedDepartment = Departments.FirstOrDefault(d => d.Id == existing.Id);
            NewDepartmentName = string.Empty;
            StatusMessage = "El area ya existia y fue seleccionada.";
            return;
        }

        var department = await _departmentRepository.AddAsync(new Department
        {
            CompanyId = _currentCompanyId,
            Name = normalizedName,
            Company = null!
        }).ConfigureAwait(false);

        await LoadLookupsAsync().ConfigureAwait(false);
        SelectedDepartment = Departments.FirstOrDefault(d => d.Id == department.Id);
        NewDepartmentName = string.Empty;
        StatusMessage = "Area creada y seleccionada.";
    }

    [RelayCommand]
    public async Task CreateSite()
    {
        if (string.IsNullOrWhiteSpace(NewSiteName))
        {
            await _dialogService.ShowErrorAsync("Validacion", "Escribe el nombre de la sede antes de crearla.").ConfigureAwait(false);
            return;
        }

        var normalizedName = NewSiteName.Trim();
        var existing = await _siteRepository.GetByNameAsync(normalizedName, _currentCompanyId).ConfigureAwait(false);
        if (existing != null)
        {
            await LoadLookupsAsync().ConfigureAwait(false);
            SelectedSite = Sites.FirstOrDefault(s => s.Id == existing.Id);
            NewSiteName = string.Empty;
            StatusMessage = "La sede ya existia y fue seleccionada.";
            return;
        }

        var site = await _siteRepository.AddAsync(new Site
        {
            CompanyId = _currentCompanyId,
            Name = normalizedName,
            Code = BuildSiteCode(normalizedName),
            IsActive = true,
            Company = null!
        }).ConfigureAwait(false);

        await LoadLookupsAsync().ConfigureAwait(false);
        SelectedSite = Sites.FirstOrDefault(s => s.Id == site.Id);
        NewSiteName = string.Empty;
        StatusMessage = "Sede creada y seleccionada.";
    }

    [RelayCommand]
    public async Task CreateResponsible()
    {
        if (string.IsNullOrWhiteSpace(NewResponsibleName))
        {
            await _dialogService.ShowErrorAsync("Validacion", "Escribe el nombre del responsable antes de crearlo.").ConfigureAwait(false);
            return;
        }

        var normalizedName = NewResponsibleName.Trim();
        var existing = Employees.FirstOrDefault(e => string.Equals(e.FullName, normalizedName, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            SelectedEmployee = existing;
            NewResponsibleName = string.Empty;
            NewResponsibleEmail = null;
            StatusMessage = "El responsable ya existia y fue seleccionado.";
            return;
        }

        var nameParts = normalizedName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var employee = await _employeeRepository.AddAsync(new Employee
        {
            CompanyId = _currentCompanyId,
            DepartmentId = SelectedDepartment?.Id,
            FirstName = nameParts[0],
            LastName = nameParts.Length > 1 ? nameParts[1] : string.Empty,
            Email = string.IsNullOrWhiteSpace(NewResponsibleEmail) ? null : NewResponsibleEmail.Trim(),
            Position = "Colaborador",
            IsActive = true,
            Company = null!
        }).ConfigureAwait(false);

        await LoadLookupsAsync().ConfigureAwait(false);
            SelectedEmployee = Employees.FirstOrDefault(e => e.Id == employee.Id);
            NewResponsibleName = string.Empty;
            NewResponsibleEmail = null;
            StatusMessage = "Responsable creado y seleccionado.";
            OnPropertyChanged(nameof(CurrentAssignmentSummary));
        }

    [RelayCommand]
    public async Task AddMaintenanceRecord()
    {
        if (Id == 0 || IsNewAsset)
        {
            await _dialogService.ShowErrorAsync("No disponible", "Primero guarda el activo antes de agregar mantenciones.").ConfigureAwait(false);
            return;
        }

        await _dialogService.ShowMessageAsync("Proximamente", "La captura dedicada de mantenciones es el siguiente paso. El modelo de datos ya esta preparado.").ConfigureAwait(false);
    }

    [RelayCommand]
    public async Task AttachDeliveryDocument()
    {
        await AttachDocumentAsync(DocumentKind.DeliveryReceipt, "Acta de entrega adjuntada.").ConfigureAwait(false);
    }

    [RelayCommand]
    public async Task AttachMaintenanceDocument()
    {
        await AttachDocumentAsync(DocumentKind.MaintenanceEvidence, "Documento de mantencion adjuntado.").ConfigureAwait(false);
    }

    [RelayCommand]
    public async Task OpenDocument(AssetDocument? document)
    {
        document ??= SelectedDocument;
        if (document == null)
        {
            await _dialogService.ShowErrorAsync("Documento", "Selecciona un documento para abrirlo.").ConfigureAwait(false);
            return;
        }

        try
        {
            await _fileLauncherService.OpenAsync(document.FilePath).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Documento", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task PrintLabel()
    {
        if (IsNewAsset || Id == 0)
        {
            await _dialogService.ShowErrorAsync("Impresion no disponible", "Guarda el activo primero para emitir una etiqueta final.").ConfigureAwait(false);
            return;
        }

        await _labelPrintService.PrintAssetLabelAsync(BuildPreviewAsset()).ConfigureAwait(false);
    }

    private async Task AttachDocumentAsync(DocumentKind kind, string successMessage)
    {
        if (Id == 0 || IsNewAsset)
        {
            await _dialogService.ShowErrorAsync("No disponible", "Guarda el activo antes de adjuntar documentos.").ConfigureAwait(false);
            return;
        }

        var filePath = await _dialogService.ShowOpenFileDialogAsync(
            "Archivos compatibles (*.pdf;*.png;*.jpg;*.jpeg;*.doc;*.docx)|*.pdf;*.png;*.jpg;*.jpeg;*.doc;*.docx|Todos los archivos (*.*)|*.*")
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(filePath))
            return;

        await _operationsService.AddAssetDocumentAsync(new AssetDocument
        {
            AssetId = Id,
            CompanyId = _currentCompanyId,
            Kind = kind,
            FileName = Path.GetFileName(filePath),
            FilePath = filePath,
            Notes = $"{kind} cargado desde escritorio"
        }).ConfigureAwait(false);

        Documents = new ObservableCollection<AssetDocument>(
            await _operationsService.GetAssetDocumentsAsync(Id).ConfigureAwait(false));

        StatusMessage = successMessage;
    }

    private Asset BuildPreviewAsset()
    {
        return new Asset
        {
            Id = Id,
            InternalCode = InternalCode,
            Name = AssetName,
            Brand = Brand,
            Model = AssetModel,
            VendorName = VendorName,
            SerialNumber = SerialNumber,
            Specifications = Specifications,
            Category = Category,
            Status = Status,
            SiteId = SelectedSite?.Id,
            Site = SelectedSite,
            Location = Location,
            CostCenter = CostCenter,
            AcquisitionCost = AcquisitionCost,
            PurchaseDate = PurchaseDate,
            WarrantyExpiration = WarrantyExpiration,
            Notes = Notes,
            CompanyId = _currentCompanyId,
            DepartmentId = SelectedDepartment?.Id,
            AssignedEmployeeId = SelectedEmployee?.Id,
            AssignedEmployee = SelectedEmployee,
            Department = SelectedDepartment,
            Company = null!
        };
    }

    private void ResetForm()
    {
        Id = 0;
        InternalCode = string.Empty;
        AssetName = string.Empty;
        Brand = null;
        AssetModel = null;
        VendorName = null;
        SerialNumber = null;
        Specifications = null;
        Category = AssetCategory.Other;
        Status = AssetStatus.Active;
        Location = null;
        CostCenter = null;
        AcquisitionCost = null;
        PurchaseDate = null;
        WarrantyExpiration = null;
        Notes = null;
        SelectedSite = null;
        SelectedDepartment = null;
        SelectedEmployee = null;
        SelectedCostCenter = null;
        NewSiteName = string.Empty;
        NewDepartmentName = string.Empty;
        NewResponsibleName = string.Empty;
        NewResponsibleEmail = null;
        MaintenanceRecords.Clear();
        AssignmentHistory.Clear();
        Documents.Clear();
        RelatedAccessAccounts.Clear();
        _originalAsset = null;
        _originalAssignedEmployeeId = null;
        _originalDepartmentId = null;
        _originalSiteId = null;
        _originalLocation = null;
        OnPropertyChanged(nameof(DisplayInternalCode));
        OnPropertyChanged(nameof(PreviewInternalCode));
        OnPropertyChanged(nameof(PurchaseDateValue));
        OnPropertyChanged(nameof(WarrantyExpirationValue));
        OnPropertyChanged(nameof(CurrentAssignmentSummary));
        NotifyRelatedAccessSummariesChanged();
    }

    private async Task LoadLookupsAsync()
    {
        Sites = new ObservableCollection<Site>(
            await _siteRepository.GetByCompanyAsync(_currentCompanyId).ConfigureAwait(false));
        Departments = new ObservableCollection<Department>(
            await _departmentRepository.GetByCompanyAsync(_currentCompanyId).ConfigureAwait(false));
        Employees = new ObservableCollection<Employee>(
            await _employeeRepository.GetByCompanyAsync(_currentCompanyId).ConfigureAwait(false));
        CostCenters = new ObservableCollection<CostCenterAccount>(
            await _budgetService.GetCostCentersAsync(_currentCompanyId).ConfigureAwait(false));
    }

    private async Task LoadCompanyContextAsync()
    {
        var company = await _companyService.GetByIdAsync(_currentCompanyId).ConfigureAwait(false);
        _currentCompanyCode = string.IsNullOrWhiteSpace(company?.Code) ? "EMP" : company.Code.Trim().ToUpperInvariant();
        OnPropertyChanged(nameof(PreviewInternalCode));
        OnPropertyChanged(nameof(DisplayInternalCode));
    }

    private static string GetCategoryPrefix(AssetCategory category)
    {
        return EnumHelper.GetCategoryPrefix(category);
    }

    private static string BuildSiteCode(string siteName)
    {
        var cleaned = new string(siteName
            .Where(char.IsLetterOrDigit)
            .Take(4)
            .ToArray())
            .ToUpperInvariant();

        return string.IsNullOrWhiteSpace(cleaned) ? "SITE" : cleaned;
    }

    private void EnsureLegacyCostCenterOption(string? costCenterCode)
    {
        if (string.IsNullOrWhiteSpace(costCenterCode))
        {
            return;
        }

        if (CostCenters.Any(c => MatchesCostCenter(c, costCenterCode)))
        {
            return;
        }

        CostCenters.Insert(0, new CostCenterAccount
        {
            CompanyId = _currentCompanyId,
            Code = costCenterCode.Trim(),
            Name = "Centro legado pendiente de homologar"
        });
    }

    private static bool MatchesCostCenter(CostCenterAccount account, string? costCenterCode)
    {
        return !string.IsNullOrWhiteSpace(costCenterCode) &&
               string.Equals(account.Code, costCenterCode.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private void NotifyRelatedAccessSummariesChanged()
    {
        OnPropertyChanged(nameof(RelatedAccessAccountsCount));
        OnPropertyChanged(nameof(RelatedAccessEmployeesCount));
        OnPropertyChanged(nameof(RelatedAccessLicensesCount));
        OnPropertyChanged(nameof(AssetUsageModeSummary));
        OnPropertyChanged(nameof(RelatedEmployeesSummary));
        OnPropertyChanged(nameof(RelatedLicensesSummary));
        OnPropertyChanged(nameof(SharedUseOperationalSummary));
        OnPropertyChanged(nameof(RelatedAccessAccountsSummary));
    }
}
