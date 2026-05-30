using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public partial class AssetListViewModel : BaseViewModel
{
    private readonly IAssetService _assetService;
    private readonly IDialogService _dialogService;
    private readonly IExportService _exportService;
    private readonly IFileLauncherService _fileLauncherService;
    private readonly INavigationService _navigationService;
    private readonly AssetDetailViewModel _assetDetailViewModel;
    private readonly ILabelPrintService _labelPrintService;
    private int _currentCompanyId;

    [ObservableProperty]
    private ObservableCollection<Asset> assets = [];

    [ObservableProperty]
    private ObservableCollection<Asset> filteredAssets = [];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private AssetCategory? selectedCategory;

    [ObservableProperty]
    private AssetStatus? selectedStatus;

    [ObservableProperty]
    private Asset? selectedAsset;

    public AssetListViewModel(
        IAssetService assetService,
        IDialogService dialogService,
        IExportService exportService,
        IFileLauncherService fileLauncherService,
        INavigationService navigationService,
        AssetDetailViewModel assetDetailViewModel,
        ILabelPrintService labelPrintService)
    {
        _assetService = assetService;
        _dialogService = dialogService;
        _exportService = exportService;
        _fileLauncherService = fileLauncherService;
        _navigationService = navigationService;
        _assetDetailViewModel = assetDetailViewModel;
        _labelPrintService = labelPrintService;

        _assetDetailViewModel.AssetSaved += OnAssetSaved;
        _assetDetailViewModel.EditCancelled += OnEditCancelled;

        Title = "Inventario TI";
    }

    public void SetCurrentCompany(int companyId)
    {
        _currentCompanyId = companyId;
        _assetDetailViewModel.SetCurrentCompany(companyId);
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnSelectedCategoryChanged(AssetCategory? value) => ApplyFilter();
    partial void OnSelectedStatusChanged(AssetStatus? value) => ApplyFilter();

    [RelayCommand]
    public async Task LoadAssets()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Cargando activos...";
            var result = await _assetService.GetByCompanyAsync(_currentCompanyId).ConfigureAwait(false);

            Assets.Clear();
            foreach (var asset in result)
                Assets.Add(asset);

            ApplyFilter();
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error", $"No se pudieron cargar los activos: {ex.Message}").ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilter()
    {
        FilteredAssets.Clear();
        var filtered = Assets.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var lower = SearchText.ToLowerInvariant();
            filtered = filtered.Where(a =>
                a.InternalCode.ToLowerInvariant().Contains(lower) ||
                a.Name.ToLowerInvariant().Contains(lower) ||
                (a.Brand?.ToLowerInvariant().Contains(lower) ?? false) ||
                (a.Model?.ToLowerInvariant().Contains(lower) ?? false) ||
                (a.SerialNumber?.ToLowerInvariant().Contains(lower) ?? false) ||
                (a.Site?.Name?.ToLowerInvariant().Contains(lower) ?? false) ||
                (a.Location?.ToLowerInvariant().Contains(lower) ?? false) ||
                (a.CostCenter?.ToLowerInvariant().Contains(lower) ?? false));
        }

        if (SelectedCategory.HasValue)
            filtered = filtered.Where(a => a.Category == SelectedCategory.Value);

        if (SelectedStatus.HasValue)
            filtered = filtered.Where(a => a.Status == SelectedStatus.Value);

        foreach (var asset in filtered)
            FilteredAssets.Add(asset);

        StatusMessage = $"Mostrando {FilteredAssets.Count} de {Assets.Count} activos";
    }

    [RelayCommand]
    public void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedCategory = null;
        SelectedStatus = null;
    }

    [RelayCommand]
    public async Task AddAsset()
    {
        await _assetDetailViewModel.LoadForNewAsync(_currentCompanyId).ConfigureAwait(false);
        _navigationService.Navigate(_assetDetailViewModel);
    }

    [RelayCommand]
    public async Task EditAsset()
    {
        if (SelectedAsset == null) return;
        await _assetDetailViewModel.LoadForEditAsync(SelectedAsset.Id).ConfigureAwait(false);
        _navigationService.Navigate(_assetDetailViewModel);
    }

    [RelayCommand]
    public async Task DeleteAsset()
    {
        if (SelectedAsset == null) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Confirmar eliminacion",
            $"¿Eliminar el activo '{SelectedAsset.Name}' ({SelectedAsset.InternalCode})?\n\nEsta accion no se puede deshacer.")
            .ConfigureAwait(false);

        if (!confirm) return;

        try
        {
            IsBusy = true;
            await _assetService.DeleteAsync(SelectedAsset.Id).ConfigureAwait(false);
            await LoadAssetsCommand.ExecuteAsync(null).ConfigureAwait(false);
            StatusMessage = "Activo eliminado correctamente.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error al eliminar", $"No se pudo eliminar el activo: {ex.Message}").ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ExportCsv()
    {
        var path = await _dialogService.ShowSaveFileDialogAsync("CSV Files (*.csv)|*.csv", "assets_export.csv")
            .ConfigureAwait(false);
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            await _exportService.ExportToCsvAsync(FilteredAssets, path).ConfigureAwait(false);
            await _dialogService.ShowMessageAsync("Exportacion completada", $"Se exportaron {FilteredAssets.Count} activos a CSV.\n{path}").ConfigureAwait(false);
            await _fileLauncherService.ShareAsync(path, "Exportar activos CSV").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error de exportacion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task ExportJson()
    {
        var path = await _dialogService.ShowSaveFileDialogAsync("JSON Files (*.json)|*.json", "assets_export.json")
            .ConfigureAwait(false);
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            await _exportService.ExportToJsonAsync(FilteredAssets, path).ConfigureAwait(false);
            await _dialogService.ShowMessageAsync("Exportacion completada", $"Se exportaron {FilteredAssets.Count} activos a JSON.\n{path}").ConfigureAwait(false);
            await _fileLauncherService.ShareAsync(path, "Exportar activos JSON").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error de exportacion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task ExportExcel()
    {
        var path = await _dialogService.ShowSaveFileDialogAsync("Excel Files (*.xlsx)|*.xlsx", "assets_export.xlsx")
            .ConfigureAwait(false);
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            await _exportService.ExportToExcelAsync(FilteredAssets, path).ConfigureAwait(false);
            await _dialogService.ShowMessageAsync("Exportacion completada", $"Se exportaron {FilteredAssets.Count} activos a Excel (.xlsx).\n{path}").ConfigureAwait(false);
            await _fileLauncherService.ShareAsync(path, "Exportar activos Excel").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error de exportacion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task PrintLabel()
    {
        if (SelectedAsset == null)
            return;

        try
        {
            await _labelPrintService.PrintAssetLabelAsync(SelectedAsset).ConfigureAwait(false);
            StatusMessage = $"Etiqueta enviada a impresion para {SelectedAsset.InternalCode}.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error de impresion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task Refresh()
    {
        await LoadAssetsCommand.ExecuteAsync(null).ConfigureAwait(false);
    }

    private async void OnAssetSaved(object? sender, EventArgs e)
    {
        _navigationService.Navigate(this);
        await LoadAssetsCommand.ExecuteAsync(null).ConfigureAwait(false);
    }

    private void OnEditCancelled(object? sender, EventArgs e)
    {
        _navigationService.Navigate(this);
    }
}
