using System.Collections.ObjectModel;
using ITInventorySystem.Models;
using ITInventorySystem.ViewModels;
using ZXing.Net.Maui;

namespace ITInventorySystem.Tablet.Views;

public partial class MassInventoryPage : ContentPage
{
    private const int MaxVisibleResults = 40;
    private readonly AssetListViewModel _viewModel;
    private readonly ObservableCollection<ScanResultItem> _results = [];
    private readonly HashSet<string> _seenCodes = new(StringComparer.OrdinalIgnoreCase);
    private bool _isHandlingResult;
    private bool _isClosing;
    private string? _latestCode;

    public MassInventoryPage(AssetListViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        ScanResultsView.ItemsSource = _results;

        BarcodeReader.Options = new BarcodeReaderOptions
        {
            AutoRotate = true,
            Multiple = false,
            Formats = BarcodeFormats.OneDimensional | BarcodeFormats.TwoDimensional
        };

        UpdateSummary();
    }

    protected override async void OnAppearing()
    {
        try
        {
            base.OnAppearing();

            var status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                await DisplayAlertAsync("Camara requerida", "Debes permitir acceso a la camara para el conteo masivo.", "Aceptar");
                await CloseAsync();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Inventario masivo", $"No se pudo iniciar la camara: {ex.Message}", "Aceptar");
            await CloseAsync();
        }
    }

    private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        if (_isHandlingResult || _isClosing)
        {
            return;
        }

        var value = e.Results.FirstOrDefault()?.Value;
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        _isHandlingResult = true;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                RegisterCode(value.Trim());
                await Task.Delay(900);
            }
            finally
            {
                _isHandlingResult = false;
            }
        });
    }

    private void RegisterCode(string code)
    {
        _latestCode = code;
        if (_seenCodes.Contains(code))
        {
            _results.Insert(0, new ScanResultItem
            {
                Title = code,
                Detail = "Lectura repetida en esta ronda",
                Footer = "Ya estaba contado en la sesion actual"
            });
            TrimResults();
            UpdateSummary();
            return;
        }

        _seenCodes.Add(code);
        var asset = _viewModel.Assets.FirstOrDefault(a =>
            string.Equals(a.InternalCode, code, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a.SerialNumber, code, StringComparison.OrdinalIgnoreCase));

        if (asset == null)
        {
            _results.Insert(0, new ScanResultItem
            {
                Title = code,
                Detail = "No existe en el inventario actual",
                Footer = "Revisa si pertenece a otra empresa o si falta registrarlo"
            });
        }
        else
        {
            _results.Insert(0, new ScanResultItem
            {
                Title = asset.InternalCode,
                Detail = $"{asset.Name} | {asset.Location ?? "Sin ubicacion"}",
                Footer = $"{asset.Category} | {asset.Status}"
            });
        }

        TrimResults();
        UpdateSummary();
    }

    private void TrimResults()
    {
        while (_results.Count > MaxVisibleResults)
        {
            _results.RemoveAt(_results.Count - 1);
        }
    }

    private void UpdateSummary()
    {
        var matched = _results.Count(r => r.Detail != "No existe en el inventario actual");
        var missing = _results.Count(r => r.Detail == "No existe en el inventario actual");
        SummaryLabel.Text = $"Escaneados: {_seenCodes.Count} | encontrados: {matched} | no encontrados: {missing}";
    }

    private async void OnEnterCodeClicked(object? sender, EventArgs e)
    {
        var code = await DisplayPromptAsync(
            "Codigo manual",
            "Ingresa el codigo del activo.",
            "Agregar",
            "Cancelar",
            "Codigo interno");

        if (string.IsNullOrWhiteSpace(code))
        {
            return;
        }

        RegisterCode(code.Trim());
    }

    private void OnToggleTorchClicked(object? sender, EventArgs e)
    {
        BarcodeReader.IsTorchOn = !BarcodeReader.IsTorchOn;
    }

    private async void OnApplyLatestClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_latestCode))
        {
            await DisplayAlertAsync("Inventario masivo", "Todavia no hay una lectura para aplicar al listado.", "Aceptar");
            return;
        }

        _viewModel.SearchText = _latestCode;
        await CloseAsync();
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await CloseAsync();
    }

    private async Task CloseAsync()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        BarcodeReader.IsTorchOn = false;
        BarcodeReader.IsEnabled = false;

        if (Navigation.ModalStack.Contains(this))
        {
            await Navigation.PopModalAsync();
        }
        else if (Navigation.NavigationStack.Contains(this))
        {
            await Navigation.PopAsync();
        }
    }

    private sealed class ScanResultItem
    {
        public string Title { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public string Footer { get; set; } = string.Empty;
    }
}
