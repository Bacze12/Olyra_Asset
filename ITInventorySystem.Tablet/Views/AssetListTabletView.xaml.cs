using ITInventorySystem.ViewModels;
using ZXing.Net.Maui;

namespace ITInventorySystem.Tablet.Views;

public partial class AssetListTabletView : ContentView
{
    private static Page HostPage => Application.Current!.Windows[0].Page!;

    public AssetListTabletView()
    {
        InitializeComponent();
    }

    private async void OnScanCodeClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not AssetListViewModel viewModel)
        {
            return;
        }

        if (BarcodeScanning.IsSupported && DeviceInfo.Platform == DevicePlatform.Android)
        {
            var scannerPage = new BarcodeScannerPage(code =>
            {
                viewModel.SearchText = code;
            });

            await HostPage.Navigation.PushModalAsync(scannerPage);
            return;
        }

        var scannedCode = await HostPage.DisplayPromptAsync(
            "Buscar codigo",
            "Ingresa o pega el codigo leido por lector o pistola USB.",
            "Buscar",
            "Cancelar",
            "Codigo interno");

        if (string.IsNullOrWhiteSpace(scannedCode))
        {
            return;
        }

        viewModel.SearchText = scannedCode.Trim();
    }

    private async void OnMassInventoryClicked(object? sender, EventArgs e)
    {
        if (BindingContext is not AssetListViewModel viewModel)
        {
            return;
        }

        try
        {
            if (BarcodeScanning.IsSupported && DeviceInfo.Platform == DevicePlatform.Android)
            {
                var page = new MassInventoryPage(viewModel);
                await HostPage.Navigation.PushModalAsync(page);
                return;
            }

            var scannedCode = await HostPage.DisplayPromptAsync(
                "Inventario masivo",
                "Ingresa o pega un codigo para iniciar el conteo manual.",
                "Aplicar",
                "Cancelar",
                "Codigo interno");

            if (!string.IsNullOrWhiteSpace(scannedCode))
            {
                viewModel.SearchText = scannedCode.Trim();
            }
        }
        catch (Exception ex)
        {
            await HostPage.DisplayAlertAsync("Inventario masivo", $"No se pudo abrir el modo masivo: {ex.Message}", "Aceptar");
        }
    }
}
