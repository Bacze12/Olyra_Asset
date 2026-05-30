using System.ComponentModel;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.Tablet.Services;
using ITInventorySystem.Tablet.Views;
using ITInventorySystem.ViewModels;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.Tablet;

public partial class MainPage : ContentPage
{
    private const double SidebarWidth = 270;
    private const double CompactBreakpoint = 1500;
    private readonly MainViewModel _viewModel;
    private readonly TabletSyncService _tabletSyncService;
    private readonly IDatabaseBackupService _databaseBackupService;
    private INotifyPropertyChanged? _currentChildViewModel;
    private bool _isCompactLayout;
    private bool _isSidebarOpen = true;

    public MainPage(MainViewModel viewModel, TabletSyncService tabletSyncService, IDatabaseBackupService databaseBackupService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _tabletSyncService = tabletSyncService;
        _databaseBackupService = databaseBackupService;
        BindingContext = _viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        SizeChanged += OnMainPageSizeChanged;
        UpdateHeader(_viewModel);
        ApplyResponsiveLayout(forceState: true);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_viewModel.CurrentView == null)
        {
            await _viewModel.InitializeCommand.ExecuteAsync(null);
            RenderCurrentView();
        }

        ApplyResponsiveLayout(forceState: true);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentView))
        {
            MainThread.BeginInvokeOnMainThread(RenderCurrentView);
        }
    }

    private void RenderCurrentView()
    {
        if (_viewModel.CurrentView == null)
        {
            ViewHost.Content = null;
            UpdateHeader(_viewModel);
            return;
        }

        if (_currentChildViewModel != null)
        {
            _currentChildViewModel.PropertyChanged -= OnChildViewModelPropertyChanged;
            _currentChildViewModel = null;
        }

        View view = _viewModel.CurrentView switch
        {
            CompanySelectorViewModel vm => new CompanySelectorTabletView { BindingContext = vm },
            CorporateDashboardViewModel vm => new CorporateDashboardTabletView { BindingContext = vm },
            DashboardViewModel vm => new DashboardTabletView { BindingContext = vm },
            AssetListViewModel vm => new AssetListTabletView { BindingContext = vm },
            CollaboratorsViewModel vm => new CollaboratorsTabletView { BindingContext = vm },
            AssetDetailViewModel vm => new AssetDetailTabletView { BindingContext = vm },
            OperationsViewModel vm => new OperationsTabletView { BindingContext = vm },
            BudgetsViewModel vm => new BudgetsTabletView { BindingContext = vm },
            _ => new VerticalStackLayout
            {
                Children =
                {
                    new Label
                    {
                        Text = "Vista no disponible en tablet.",
                        TextColor = Colors.White
                    }
                }
            }
        };

        ViewHost.Content = view;

        if (_isCompactLayout && _isSidebarOpen)
        {
            CloseSidebar();
        }

        if (_viewModel.CurrentView is INotifyPropertyChanged child)
        {
            _currentChildViewModel = child;
            _currentChildViewModel.PropertyChanged += OnChildViewModelPropertyChanged;
        }

        UpdateHeader(_viewModel.CurrentView as BaseViewModel ?? _viewModel);
    }

    private void OnChildViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not BaseViewModel childViewModel)
        {
            return;
        }

        if (e.PropertyName is nameof(BaseViewModel.Title) or nameof(BaseViewModel.StatusMessage) or nameof(BaseViewModel.IsBusy))
        {
            MainThread.BeginInvokeOnMainThread(() => UpdateHeader(childViewModel));
        }
    }

    private void UpdateHeader(BaseViewModel source)
    {
        HeaderTitleLabel.Text = string.IsNullOrWhiteSpace(source.Title)
            ? "IT Inventory Tablet"
            : source.Title;

        HeaderStatusLabel.Text = string.IsNullOrWhiteSpace(source.StatusMessage)
            ? "Offline-first para escritorio, terreno y control detallado."
            : source.StatusMessage;
    }

    private void OnMainPageSizeChanged(object? sender, EventArgs e)
    {
        ApplyResponsiveLayout();
    }

    private void ApplyResponsiveLayout(bool forceState = false)
    {
        if (Width <= 0)
        {
            return;
        }

        var shouldUseCompact = Width < CompactBreakpoint;
        if (forceState || shouldUseCompact != _isCompactLayout)
        {
            _isCompactLayout = shouldUseCompact;
            _isSidebarOpen = !_isCompactLayout;
        }

        if (_isCompactLayout)
        {
            SidebarColumn.Width = _isSidebarOpen ? new GridLength(SidebarWidth) : new GridLength(0);
            SidebarOverlay.IsVisible = _isSidebarOpen;
            SidebarToggleButton.IsVisible = true;
            SidebarToggleButton.Text = _isSidebarOpen ? "Ocultar menu" : "Menu";
        }
        else
        {
            SidebarColumn.Width = new GridLength(SidebarWidth);
            SidebarOverlay.IsVisible = false;
            SidebarToggleButton.IsVisible = true;
            SidebarToggleButton.Text = "Ocultar menu";
            _isSidebarOpen = true;
        }

        SidebarPanel.IsVisible = !_isCompactLayout || _isSidebarOpen;
    }

    private void CloseSidebar()
    {
        if (!_isCompactLayout)
        {
            return;
        }

        _isSidebarOpen = false;
        ApplyResponsiveLayout();
    }

    private void ToggleSidebar()
    {
        if (_isCompactLayout)
        {
            _isSidebarOpen = !_isSidebarOpen;
        }
        else
        {
            _isSidebarOpen = !_isSidebarOpen;
            SidebarColumn.Width = _isSidebarOpen ? new GridLength(SidebarWidth) : new GridLength(0);
            SidebarPanel.IsVisible = _isSidebarOpen;
            SidebarToggleButton.Text = _isSidebarOpen ? "Ocultar menu" : "Mostrar menu";
            return;
        }

        ApplyResponsiveLayout();
    }

    private void OnToggleSidebarClicked(object? sender, EventArgs e)
    {
        ToggleSidebar();
    }

    private void OnSidebarOverlayTapped(object? sender, TappedEventArgs e)
    {
        CloseSidebar();
    }

    private async void OnScanCodeClicked(object? sender, EventArgs e)
    {
        if (_viewModel.CurrentView is not AssetListViewModel assetListViewModel)
        {
            await DisplayAlertAsync("Escaneo", "Abre primero el modulo de Activos para buscar por codigo, QR o lector USB.", "Aceptar");
            return;
        }

        var scannedCode = await DisplayPromptAsync(
            "Escanear codigo",
            "Ingresa o pega el codigo leido por QR, lector o pistola.",
            "Buscar",
            "Cancelar",
            "Codigo interno");

        if (string.IsNullOrWhiteSpace(scannedCode))
        {
            return;
        }

        assetListViewModel.SearchText = scannedCode.Trim();
        UpdateHeader(assetListViewModel);
    }

    private async void OnSyncUsbClicked(object? sender, EventArgs e)
    {
        try
        {
            var filePath = await _tabletSyncService.ExportBundleAsync();
            await _tabletSyncService.ShareBundleAsync(filePath);
            await DisplayAlertAsync(
                "Sincronizacion preparada",
                "Se genero un paquete JSON con inventario, licencias, centros de costo y presupuestos para moverlo al PC por USB o compartirlo.",
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error de sincronizacion", ex.Message, "Aceptar");
        }
    }

    private async void OnExportBackupClicked(object? sender, EventArgs e)
    {
        try
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "backups", _databaseBackupService.GetDefaultBackupFileName());
            await _databaseBackupService.ExportBackupAsync(path);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Compartir backup local",
                File = new ShareFile(path)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Backup", ex.Message, "Aceptar");
        }
    }

    private async void OnRestoreBackupClicked(object? sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.Default.PickAsync();
            if (result?.FullPath == null)
            {
                return;
            }

            await _databaseBackupService.RestoreBackupAsync(result.FullPath);
            await DisplayAlertAsync("Backup restaurado", "La base local fue reemplazada con el archivo seleccionado. Cierra y vuelve a abrir la app para refrescar todo el estado.", "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Backup", ex.Message, "Aceptar");
        }
    }
}
