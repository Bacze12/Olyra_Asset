using Microsoft.Maui.ApplicationModel;
using ZXing.Net.Maui;

namespace ITInventorySystem.Tablet.Views;

public partial class BarcodeScannerPage : ContentPage
{
    private readonly Action<string> _onCodeScanned;
    private bool _isHandlingResult;

    public BarcodeScannerPage(Action<string> onCodeScanned)
    {
        InitializeComponent();
        _onCodeScanned = onCodeScanned;

        BarcodeReader.Options = new BarcodeReaderOptions
        {
            AutoRotate = true,
            Multiple = false,
            Formats = BarcodeFormats.OneDimensional | BarcodeFormats.TwoDimensional
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted)
        {
            await DisplayAlertAsync("Camara requerida", "Debes permitir acceso a la camara para escanear codigos.", "Aceptar");
            await CloseAsync();
        }
    }

    private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        if (_isHandlingResult)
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
            _onCodeScanned(value.Trim());
            await CloseAsync();
        });
    }

    private async void OnEnterCodeClicked(object? sender, EventArgs e)
    {
        var code = await DisplayPromptAsync(
            "Codigo manual",
            "Ingresa el codigo del activo.",
            "Buscar",
            "Cancelar",
            "Codigo interno");

        if (string.IsNullOrWhiteSpace(code))
        {
            return;
        }

        _onCodeScanned(code.Trim());
        await CloseAsync();
    }

    private void OnToggleTorchClicked(object? sender, EventArgs e)
    {
        BarcodeReader.IsTorchOn = !BarcodeReader.IsTorchOn;
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await CloseAsync();
    }

    private async Task CloseAsync()
    {
        if (Navigation.ModalStack.Contains(this))
        {
            await Navigation.PopModalAsync();
        }
        else if (Navigation.NavigationStack.Contains(this))
        {
            await Navigation.PopAsync();
        }
    }
}
