using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public partial class MainViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly ISyncBridgeService _syncBridgeService;
    private readonly IDatabaseBackupService _databaseBackupService;
    private readonly CorporateDashboardViewModel _corporateDashboardViewModel;
    private readonly DashboardViewModel _dashboardViewModel;
    private readonly AssetListViewModel _assetListViewModel;
    private readonly CollaboratorsViewModel _collaboratorsViewModel;
    private readonly CompanySelectorViewModel _companySelectorViewModel;
    private readonly OperationsViewModel _operationsViewModel;
    private readonly BudgetsViewModel _budgetsViewModel;

    [ObservableProperty] private object? currentView;
    [ObservableProperty] private Company? currentCompany;
    [ObservableProperty] private bool isCorporateDashboardActive;
    [ObservableProperty] private bool isDashboardActive;
    [ObservableProperty] private bool isAssetsActive;
    [ObservableProperty] private bool isCollaboratorsActive;
    [ObservableProperty] private bool isOperationsActive;
    [ObservableProperty] private bool isBudgetsActive;

    public MainViewModel(
        INavigationService navigationService,
        IDialogService dialogService,
        ISyncBridgeService syncBridgeService,
        IDatabaseBackupService databaseBackupService,
        CorporateDashboardViewModel corporateDashboardViewModel,
        DashboardViewModel dashboardViewModel,
        AssetListViewModel assetListViewModel,
        CollaboratorsViewModel collaboratorsViewModel,
        CompanySelectorViewModel companySelectorViewModel,
        OperationsViewModel operationsViewModel,
        BudgetsViewModel budgetsViewModel)
    {
        _navigationService = navigationService;
        _dialogService = dialogService;
        _syncBridgeService = syncBridgeService;
        _databaseBackupService = databaseBackupService;
        _corporateDashboardViewModel = corporateDashboardViewModel;
        _dashboardViewModel = dashboardViewModel;
        _assetListViewModel = assetListViewModel;
        _collaboratorsViewModel = collaboratorsViewModel;
        _companySelectorViewModel = companySelectorViewModel;
        _operationsViewModel = operationsViewModel;
        _budgetsViewModel = budgetsViewModel;

        _navigationService.NavigationChanged += (_, e) => CurrentView = e.ViewModel;
        Title = "Sistema de Inventario TI";
    }

    [RelayCommand]
    public async Task ImportTabletSync()
    {
        try
        {
            var path = await _dialogService.ShowOpenFileDialogAsync("Respaldo o sync (*.db;*.sqlite;*.json)|*.db;*.sqlite;*.json|Paquete sync (*.json)|*.json|Respaldo SQLite (*.db;*.sqlite)|*.db;*.sqlite");
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            IsBusy = true;
            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension == ".json")
            {
                StatusMessage = "Importando sincronizacion desde tablet...";
                var result = await _syncBridgeService.ImportBundleAsync(path);
                StatusMessage = $"Sync importado. {result}";
                await _dialogService.ShowMessageAsync("Sincronizacion completada", $"Se integraron los datos de la tablet.\n\n{result}");
            }
            else
            {
                StatusMessage = "Restaurando respaldo local...";
                await _databaseBackupService.RestoreBackupAsync(path);
                StatusMessage = "Respaldo restaurado.";
                await _dialogService.ShowMessageAsync("Respaldo restaurado", "La base local fue reemplazada desde el archivo seleccionado. Si notas datos antiguos en pantalla, cambia de modulo o reinicia la app para refrescar todo el estado.");
            }

            if (CurrentCompany != null)
            {
                await NavigateToDashboardCommand.ExecuteAsync(null);
            }
        }
        catch (NotSupportedException ex)
        {
            await _dialogService.ShowMessageAsync("Sincronizacion", ex.Message);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Sincronizacion", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ExportBackup()
    {
        try
        {
            var path = await _dialogService.ShowSaveFileDialogAsync("Respaldo SQLite (*.db)|*.db", _databaseBackupService.GetDefaultBackupFileName());
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            IsBusy = true;
            StatusMessage = "Generando respaldo local...";
            await _databaseBackupService.ExportBackupAsync(path);
            StatusMessage = "Respaldo generado.";
            await _dialogService.ShowMessageAsync("Respaldo generado", $"Se exporto la base local a:\n{path}");
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Respaldo", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task NavigateToCorporateDashboard()
    {
        try
        {
            await _corporateDashboardViewModel.LoadDataCommand.ExecuteAsync(null);
            _navigationService.Navigate(_corporateDashboardViewModel);
            SetActiveSection(isCorporateDashboard: true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task NavigateToDashboard()
    {
        if (CurrentCompany == null)
            return;

        try
        {
            _dashboardViewModel.SetCurrentCompany(CurrentCompany.Id);
            await _dashboardViewModel.LoadDataCommand.ExecuteAsync(null);
            _navigationService.Navigate(_dashboardViewModel);
            SetActiveSection(isDashboard: true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task NavigateToAssets()
    {
        if (CurrentCompany == null)
            return;

        try
        {
            _assetListViewModel.SetCurrentCompany(CurrentCompany.Id);
            await _assetListViewModel.LoadAssetsCommand.ExecuteAsync(null);
            _navigationService.Navigate(_assetListViewModel);
            SetActiveSection(isAssets: true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task NavigateToCollaborators()
    {
        if (CurrentCompany == null)
            return;

        try
        {
            _collaboratorsViewModel.SetCurrentCompany(CurrentCompany.Id);
            await _collaboratorsViewModel.LoadDataCommand.ExecuteAsync(null);
            _navigationService.Navigate(_collaboratorsViewModel);
            SetActiveSection(isCollaborators: true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task ShowCompanySelector()
    {
        _navigationService.Navigate(_companySelectorViewModel);
        await _companySelectorViewModel.LoadCompaniesCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    public async Task NavigateToOperations()
    {
        if (CurrentCompany == null)
            return;

        try
        {
            _operationsViewModel.SetCurrentCompany(CurrentCompany.Id);
            await _operationsViewModel.LoadDataCommand.ExecuteAsync(null);
            _navigationService.Navigate(_operationsViewModel);
            SetActiveSection(isOperations: true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task NavigateToBudgets()
    {
        if (CurrentCompany == null)
            return;

        try
        {
            _budgetsViewModel.SetCurrentCompany(CurrentCompany.Id);
            await _budgetsViewModel.LoadDataCommand.ExecuteAsync(null);
            _navigationService.Navigate(_budgetsViewModel);
            SetActiveSection(isBudgets: true);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task Initialize()
    {
        try
        {
            _companySelectorViewModel.CompanySelected -= OnCompanySelected;
            _companySelectorViewModel.CompanySelected += OnCompanySelected;
            await _companySelectorViewModel.LoadCompaniesCommand.ExecuteAsync(null);
            _navigationService.Navigate(_companySelectorViewModel);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error de inicializacion: {ex.Message}";
        }
    }

    private async void OnCompanySelected(object? sender, Company company)
    {
        CurrentCompany = company;
        await NavigateToDashboardCommand.ExecuteAsync(null);
    }

    private void SetActiveSection(
        bool isCorporateDashboard = false,
        bool isDashboard = false,
        bool isAssets = false,
        bool isCollaborators = false,
        bool isOperations = false,
        bool isBudgets = false)
    {
        IsCorporateDashboardActive = isCorporateDashboard;
        IsDashboardActive = isDashboard;
        IsAssetsActive = isAssets;
        IsCollaboratorsActive = isCollaborators;
        IsOperationsActive = isOperations;
        IsBudgetsActive = isBudgets;
    }
}
