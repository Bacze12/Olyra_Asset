using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Helpers;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public partial class CollaboratorsViewModel : BaseViewModel
{
    private readonly ICollaboratorService _collaboratorService;
    private readonly IFileLauncherService _fileLauncherService;
    private readonly IDialogService _dialogService;
    private int _currentCompanyId;

    [ObservableProperty] private ObservableCollection<Employee> collaborators = [];
    [ObservableProperty] private ObservableCollection<Department> departments = [];
    [ObservableProperty] private ObservableCollection<Asset> assignedAssets = [];
    [ObservableProperty] private ObservableCollection<SoftwareLicenseAssignment> licenseAssignments = [];
    [ObservableProperty] private ObservableCollection<AccessAccount> accessAccounts = [];
    [ObservableProperty] private ObservableCollection<CollaboratorDocumentReference> collaboratorDocuments = [];
    [ObservableProperty] private ObservableCollection<EmployeeOffboarding> offboardingHistory = [];
    [ObservableProperty] private ObservableCollection<Asset> accountAssetOptions = [];
    [ObservableProperty] private ObservableCollection<SoftwareLicense> accountLicenseOptions = [];
    [ObservableProperty] private ObservableCollection<AccessAccountType> accessAccountTypes = new(EnumHelper.AccessAccountTypes);
    [ObservableProperty] private ObservableCollection<AccessUsageMode> accessUsageModes = new(EnumHelper.AccessUsageModes);
    [ObservableProperty] private Employee? selectedCollaborator;
    [ObservableProperty] private AccessAccount? selectedAccessAccount;
    [ObservableProperty] private CollaboratorDocumentReference? selectedDocument;
    [ObservableProperty] private Department? selectedDepartment;
    [ObservableProperty] private Asset? selectedAccessAsset;
    [ObservableProperty] private SoftwareLicense? selectedAccessLicense;
    [ObservableProperty] private string newDepartmentName = string.Empty;
    [ObservableProperty] private string firstName = string.Empty;
    [ObservableProperty] private string lastName = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string phone = string.Empty;
    [ObservableProperty] private string position = string.Empty;
    [ObservableProperty] private string accessDisplayName = string.Empty;
    [ObservableProperty] private string accessIdentifier = string.Empty;
    [ObservableProperty] private string accessNotes = string.Empty;
    [ObservableProperty] private bool isCollaboratorActive = true;
    [ObservableProperty] private bool isAccessEnabled = true;
    [ObservableProperty] private bool linkAccountToSelectedCollaborator = true;
    [ObservableProperty] private bool isEditingCollaborator;
    [ObservableProperty] private bool isEditingAccessAccount;
    [ObservableProperty] private AccessAccountType selectedAccessAccountType = AccessAccountType.IndividualUser;
    [ObservableProperty] private AccessUsageMode selectedAccessUsageMode = AccessUsageMode.Individual;
    [ObservableProperty] private string selectedCollaboratorArea = "Sin area";
    [ObservableProperty] private string selectedCollaboratorStatus = "Sin seleccion";
    [ObservableProperty] private string selectedCollaboratorSummary = "Selecciona un colaborador para ver asignaciones, licencias y documentos.";
    [ObservableProperty] private decimal selectedCollaboratorMonthlyCost;
    [ObservableProperty] private decimal selectedCollaboratorAnnualCost;

    public CollaboratorsViewModel(
        ICollaboratorService collaboratorService,
        IFileLauncherService fileLauncherService,
        IDialogService dialogService)
    {
        _collaboratorService = collaboratorService;
        _fileLauncherService = fileLauncherService;
        _dialogService = dialogService;

        Title = "Colaboradores";
        StatusMessage = "Administra personas, asignaciones, licencias y documentos firmados.";
    }

    public string FormTitle => IsEditingCollaborator ? "Editar colaborador" : "Registrar colaborador";
    public string SaveCollaboratorLabel => IsEditingCollaborator ? "Guardar cambios" : "Registrar colaborador";
    public string ToggleActiveLabel => SelectedCollaborator?.IsActive == true ? "Desactivar colaborador" : "Reactivar colaborador";
    public string DeleteCollaboratorLabel => "Eliminar colaborador";
    public string AccessFormTitle => IsEditingAccessAccount ? "Editar cuenta o acceso" : "Registrar cuenta o acceso";
    public string SaveAccessLabel => IsEditingAccessAccount ? "Guardar cuenta" : "Registrar cuenta";
    public bool HasSelectedCollaborator => SelectedCollaborator != null;
    public bool HasSelectedAccessAccount => SelectedAccessAccount != null;
    public bool HasDocuments => CollaboratorDocuments.Count > 0;

    public void SetCurrentCompany(int companyId)
    {
        _currentCompanyId = companyId;
    }

    partial void OnIsEditingCollaboratorChanged(bool value)
    {
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(SaveCollaboratorLabel));
    }

    partial void OnIsEditingAccessAccountChanged(bool value)
    {
        OnPropertyChanged(nameof(AccessFormTitle));
        OnPropertyChanged(nameof(SaveAccessLabel));
    }

    partial void OnSelectedCollaboratorChanged(Employee? value)
    {
        OnPropertyChanged(nameof(HasSelectedCollaborator));
        OnPropertyChanged(nameof(ToggleActiveLabel));

        if (value == null)
        {
            ClearForm(keepSelection: true);
            ClearAccessForm();
            ClearDetail();
            return;
        }

        FirstName = value.FirstName;
        LastName = value.LastName;
        Email = value.Email ?? string.Empty;
        Phone = value.Phone ?? string.Empty;
        Position = value.Position ?? string.Empty;
        SelectedDepartment = Departments.FirstOrDefault(item => item.Id == value.DepartmentId);
        IsCollaboratorActive = value.IsActive;
        IsEditingCollaborator = true;
        LinkAccountToSelectedCollaborator = true;
        ClearAccessForm();

        _ = LoadCollaboratorDetailAsync(value.Id);
    }

    partial void OnSelectedAccessAccountChanged(AccessAccount? value)
    {
        OnPropertyChanged(nameof(HasSelectedAccessAccount));

        if (value == null)
        {
            ClearAccessForm(resetSelection: false);
            return;
        }

        AccessDisplayName = value.DisplayName;
        AccessIdentifier = value.AccountIdentifier;
        AccessNotes = value.Notes ?? string.Empty;
        IsAccessEnabled = value.IsEnabled;
        SelectedAccessAccountType = value.AccountType;
        SelectedAccessUsageMode = value.UsageMode;
        SelectedAccessAsset = AccountAssetOptions.FirstOrDefault(item => item.Id == value.AssetId);
        SelectedAccessLicense = AccountLicenseOptions.FirstOrDefault(item => item.Id == value.SoftwareLicenseId);
        LinkAccountToSelectedCollaborator = value.EmployeeId.HasValue && value.EmployeeId == SelectedCollaborator?.Id;
        IsEditingAccessAccount = true;
    }

    partial void OnCollaboratorDocumentsChanged(ObservableCollection<CollaboratorDocumentReference> value)
    {
        OnPropertyChanged(nameof(HasDocuments));
    }

    [RelayCommand]
    public async Task LoadData()
    {
        if (_currentCompanyId <= 0)
        {
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = "Cargando colaboradores...";

            var selectedId = SelectedCollaborator?.Id;
            var employees = (await _collaboratorService.GetByCompanyAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var companyDepartments = (await _collaboratorService.GetDepartmentsAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var assets = (await _collaboratorService.GetAssetsAsync(_currentCompanyId).ConfigureAwait(false)).ToList();
            var licenses = (await _collaboratorService.GetLicensesAsync(_currentCompanyId).ConfigureAwait(false)).ToList();

            Collaborators = new ObservableCollection<Employee>(employees);
            Departments = new ObservableCollection<Department>(companyDepartments);
            AccountAssetOptions = new ObservableCollection<Asset>(assets);
            AccountLicenseOptions = new ObservableCollection<SoftwareLicense>(licenses);

            if (selectedId.HasValue)
            {
                SelectedCollaborator = Collaborators.FirstOrDefault(item => item.Id == selectedId.Value);
            }

            if (Collaborators.Count == 0)
            {
                ClearDetail();
                ClearForm();
                ClearAccessForm();
            }

            StatusMessage = $"Colaboradores cargados: {Collaborators.Count}.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Colaboradores", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public void NewCollaborator()
    {
        SelectedCollaborator = null;
        ClearForm();
        ClearAccessForm();
        ClearDetail();
    }

    [RelayCommand]
    public async Task SaveCollaborator()
    {
        try
        {
            IsBusy = true;
            var isNew = SelectedCollaborator == null || SelectedCollaborator.Id == 0;

            var collaborator = new Employee
            {
                Id = SelectedCollaborator?.Id ?? 0,
                CompanyId = _currentCompanyId,
                FirstName = FirstName.Trim(),
                LastName = LastName.Trim(),
                Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim(),
                Phone = string.IsNullOrWhiteSpace(Phone) ? null : Phone.Trim(),
                Position = string.IsNullOrWhiteSpace(Position) ? null : Position.Trim(),
                DepartmentId = SelectedDepartment?.Id,
                IsActive = IsCollaboratorActive
            };

            var saved = await _collaboratorService.SaveAsync(collaborator).ConfigureAwait(false);
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);

            if (isNew)
            {
                NewCollaborator();
                StatusMessage = $"Colaborador registrado: {saved.FullName}.";
                await _dialogService.ShowMessageAsync("Colaborador registrado", $"{saved.FullName} fue registrado correctamente.").ConfigureAwait(false);
            }
            else
            {
                SelectedCollaborator = Collaborators.FirstOrDefault(item => item.Id == saved.Id);
                StatusMessage = $"Colaborador actualizado: {saved.FullName}.";
                await _dialogService.ShowMessageAsync("Colaborador actualizado", $"{saved.FullName} fue actualizado correctamente.").ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Colaboradores", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task CreateDepartment()
    {
        try
        {
            var created = await _collaboratorService.CreateDepartmentAsync(_currentCompanyId, NewDepartmentName).ConfigureAwait(false);
            Departments = new ObservableCollection<Department>(
                await _collaboratorService.GetDepartmentsAsync(_currentCompanyId).ConfigureAwait(false));
            SelectedDepartment = Departments.FirstOrDefault(item => item.Id == created.Id);
            NewDepartmentName = string.Empty;
            StatusMessage = $"Area disponible: {created.Name}.";
            await _dialogService.ShowMessageAsync("Area creada", $"{created.Name} fue creada y quedo seleccionada.").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Areas", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task DeleteCollaborator()
    {
        if (SelectedCollaborator == null)
        {
            return;
        }

        try
        {
            var collaboratorName = SelectedCollaborator.FullName;
            var confirm = await _dialogService.ShowConfirmAsync(
                "Eliminar colaborador",
                $"Se eliminara a {collaboratorName} solo si no tiene historial ni asignaciones.")
                .ConfigureAwait(false);

            if (!confirm)
            {
                return;
            }

            IsBusy = true;
            await _collaboratorService.DeleteAsync(SelectedCollaborator.Id).ConfigureAwait(false);
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
            NewCollaborator();
            StatusMessage = $"Colaborador eliminado: {collaboratorName}.";
            await _dialogService.ShowMessageAsync("Colaborador eliminado", $"{collaboratorName} fue eliminado correctamente.").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Colaboradores", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public void NewAccessAccount()
    {
        SelectedAccessAccount = null;
        ClearAccessForm();
        LinkAccountToSelectedCollaborator = SelectedCollaborator != null;
    }

    [RelayCommand]
    public async Task SaveAccessAccount()
    {
        if (SelectedCollaborator == null && LinkAccountToSelectedCollaborator)
        {
            await _dialogService.ShowErrorAsync("Cuentas y accesos", "Primero selecciona un colaborador para ligar la cuenta personal.").ConfigureAwait(false);
            return;
        }

        try
        {
            IsBusy = true;
            var isNew = SelectedAccessAccount == null || SelectedAccessAccount.Id == 0;

            var account = new AccessAccount
            {
                Id = SelectedAccessAccount?.Id ?? 0,
                CompanyId = _currentCompanyId,
                EmployeeId = LinkAccountToSelectedCollaborator ? SelectedCollaborator?.Id : null,
                AssetId = SelectedAccessAsset?.Id,
                DepartmentId = SelectedCollaborator?.DepartmentId,
                SoftwareLicenseId = SelectedAccessLicense?.Id,
                DisplayName = AccessDisplayName.Trim(),
                AccountIdentifier = AccessIdentifier.Trim(),
                AccountType = SelectedAccessAccountType,
                UsageMode = SelectedAccessUsageMode,
                IsEnabled = IsAccessEnabled,
                Notes = string.IsNullOrWhiteSpace(AccessNotes) ? null : AccessNotes.Trim()
            };

            var saved = await _collaboratorService.SaveAccessAccountAsync(account).ConfigureAwait(false);
            if (SelectedCollaborator != null)
            {
                await LoadCollaboratorDetailAsync(SelectedCollaborator.Id).ConfigureAwait(false);
            }

            NewAccessAccount();
            StatusMessage = isNew
                ? $"Cuenta registrada: {saved.DisplayName}."
                : $"Cuenta actualizada: {saved.DisplayName}.";
            await _dialogService.ShowMessageAsync(
                isNew ? "Cuenta registrada" : "Cuenta actualizada",
                $"{saved.DisplayName} quedo guardada correctamente.").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Cuentas y accesos", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task DeleteAccessAccount()
    {
        if (SelectedAccessAccount == null)
        {
            return;
        }

        try
        {
            var accountName = SelectedAccessAccount.DisplayName;
            var confirm = await _dialogService.ShowConfirmAsync(
                "Eliminar cuenta",
                $"Se eliminara la cuenta {accountName}.")
                .ConfigureAwait(false);

            if (!confirm)
            {
                return;
            }

            IsBusy = true;
            await _collaboratorService.DeleteAccessAccountAsync(SelectedAccessAccount.Id).ConfigureAwait(false);
            if (SelectedCollaborator != null)
            {
                await LoadCollaboratorDetailAsync(SelectedCollaborator.Id).ConfigureAwait(false);
            }

            NewAccessAccount();
            StatusMessage = $"Cuenta eliminada: {accountName}.";
            await _dialogService.ShowMessageAsync("Cuenta eliminada", $"{accountName} fue eliminada correctamente.").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Cuentas y accesos", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ToggleCollaboratorActive()
    {
        if (SelectedCollaborator == null)
        {
            return;
        }

        try
        {
            var selectedId = SelectedCollaborator.Id;
            var nextState = !SelectedCollaborator.IsActive;
            var confirm = await _dialogService.ShowConfirmAsync(
                nextState ? "Reactivar colaborador" : "Desactivar colaborador",
                nextState
                    ? $"Se reactivara a {SelectedCollaborator.FullName}."
                    : $"Se desactivara a {SelectedCollaborator.FullName}. Las asignaciones historicas se mantienen.")
                .ConfigureAwait(false);

            if (!confirm)
            {
                return;
            }

            IsBusy = true;
            await _collaboratorService.SetActiveAsync(SelectedCollaborator.Id, nextState).ConfigureAwait(false);
            await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
            SelectedCollaborator = Collaborators.FirstOrDefault(item => item.Id == selectedId);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Colaboradores", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task OpenDocument(CollaboratorDocumentReference? document)
    {
        document ??= SelectedDocument;
        if (document == null)
        {
            return;
        }

        try
        {
            await _fileLauncherService.OpenAsync(document.FilePath).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Documentos", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task Refresh()
    {
        await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
    }

    private async Task LoadCollaboratorDetailAsync(int employeeId)
    {
        try
        {
            var profile = await _collaboratorService.GetProfileAsync(employeeId).ConfigureAwait(false);
            if (profile == null)
            {
                ClearDetail();
                return;
            }

            AssignedAssets = new ObservableCollection<Asset>(profile.AssignedAssets);
            LicenseAssignments = new ObservableCollection<SoftwareLicenseAssignment>(profile.LicenseAssignments);
            AccessAccounts = new ObservableCollection<AccessAccount>(profile.AccessAccounts);
            CollaboratorDocuments = new ObservableCollection<CollaboratorDocumentReference>(profile.Documents);
            OffboardingHistory = new ObservableCollection<EmployeeOffboarding>(profile.OffboardingHistory);

            SelectedCollaboratorArea = profile.Employee.Department?.Name ?? "Sin area";
            SelectedCollaboratorStatus = profile.Employee.IsActive ? "Activo" : "Inactivo";
            SelectedCollaboratorMonthlyCost = Math.Round(
                profile.LicenseAssignments
                    .Where(item => item.IsActive && item.SoftwareLicense.SeatsPurchased > 0)
                    .Sum(GetAssignmentMonthlyCost), 0);
            SelectedCollaboratorAnnualCost = profile.LicenseAssignments
                .Where(item => item.IsActive && item.SoftwareLicense.SeatsPurchased > 0)
                .Sum(GetAssignmentAnnualCost);

            SelectedCollaboratorSummary =
                $"Activos: {profile.AssignedAssetsCount} | Licencias activas: {profile.ActiveLicenseAssignmentsCount} | Cuentas: {profile.AccessAccountsCount} | Documentos: {profile.DocumentsCount} | Offboarding: {profile.OffboardingCount}";

            OnPropertyChanged(nameof(HasDocuments));
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Colaboradores", ex.Message).ConfigureAwait(false);
        }
    }

    private void ClearForm(bool keepSelection = false)
    {
        if (!keepSelection)
        {
            SelectedCollaborator = null;
        }

        FirstName = string.Empty;
        LastName = string.Empty;
        Email = string.Empty;
        Phone = string.Empty;
        Position = string.Empty;
        SelectedDepartment = null;
        IsCollaboratorActive = true;
        IsEditingCollaborator = false;
    }

    private void ClearDetail()
    {
        AssignedAssets = [];
        LicenseAssignments = [];
        AccessAccounts = [];
        CollaboratorDocuments = [];
        OffboardingHistory = [];
        SelectedCollaboratorArea = "Sin area";
        SelectedCollaboratorStatus = "Sin seleccion";
        SelectedCollaboratorSummary = "Selecciona un colaborador para ver asignaciones, licencias y documentos.";
        SelectedCollaboratorMonthlyCost = 0;
        SelectedCollaboratorAnnualCost = 0;
        OnPropertyChanged(nameof(HasDocuments));
    }

    private void ClearAccessForm(bool resetSelection = true)
    {
        if (resetSelection)
        {
            SelectedAccessAccount = null;
        }

        AccessDisplayName = string.Empty;
        AccessIdentifier = string.Empty;
        AccessNotes = string.Empty;
        IsAccessEnabled = true;
        SelectedAccessAccountType = AccessAccountType.IndividualUser;
        SelectedAccessUsageMode = AccessUsageMode.Individual;
        SelectedAccessAsset = null;
        SelectedAccessLicense = null;
        IsEditingAccessAccount = false;
        OnPropertyChanged(nameof(HasSelectedAccessAccount));
    }

    private static decimal GetAssignmentMonthlyCost(SoftwareLicenseAssignment assignment)
    {
        if (assignment.SoftwareLicense.SeatsPurchased <= 0)
        {
            return 0;
        }

        return (assignment.SoftwareLicense.MonthlyEquivalentCost / assignment.SoftwareLicense.SeatsPurchased) * assignment.Quantity;
    }

    private static decimal GetAssignmentAnnualCost(SoftwareLicenseAssignment assignment)
    {
        if (assignment.SoftwareLicense.SeatsPurchased <= 0)
        {
            return 0;
        }

        return (assignment.SoftwareLicense.GetProjectedAnnualCost() / assignment.SoftwareLicense.SeatsPurchased) * assignment.Quantity;
    }
}
