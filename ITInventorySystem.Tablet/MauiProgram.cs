using System.Globalization;
using ITInventorySystem.Data;
using ITInventorySystem.Repositories;
using ITInventorySystem.Repositories.Interfaces;
using ITInventorySystem.Services;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.Tablet.Services;
using ITInventorySystem.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ZXing.Net.Maui.Controls;

namespace ITInventorySystem.Tablet;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var culture = new CultureInfo("es-CL");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseBarcodeReader()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddDbContext<AppDbContext>(options =>
        {
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "itinventory.db");
            options.UseSqlite($"Data Source={dbPath}");
        });

        builder.Services.AddScoped<IAssetRepository, AssetRepository>();
        builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
        builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        builder.Services.AddScoped<ISiteRepository, SiteRepository>();
        builder.Services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();

        builder.Services.AddScoped<IAssetService, AssetService>();
        builder.Services.AddScoped<ICompanyService, CompanyService>();
        builder.Services.AddScoped<IExportService, ExportService>();
        builder.Services.AddScoped<ICollaboratorService, CollaboratorService>();
        builder.Services.AddScoped<IOperationsService, OperationsService>();
        builder.Services.AddScoped<IBudgetService, MobileBudgetService>();
        builder.Services.AddScoped<IAuditService, AuditService>();
        builder.Services.AddScoped<ICorporateDashboardService, CorporateDashboardService>();
        builder.Services.AddScoped<ISyncBridgeService, TabletSyncService>();
        builder.Services.AddScoped<IDatabaseBackupService, DatabaseBackupService>();
        builder.Services.AddScoped<TabletSyncService>();
        builder.Services.AddSingleton<IFileLauncherService, MobileFileLauncherService>();
        builder.Services.AddSingleton<ILabelPrintService, MobileLabelPrintService>();
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<IDialogService, MobileDialogService>();

        builder.Services.AddSingleton<CorporateDashboardViewModel>();
        builder.Services.AddSingleton<DashboardViewModel>();
        builder.Services.AddSingleton<AssetDetailViewModel>();
        builder.Services.AddSingleton<AssetListViewModel>();
        builder.Services.AddSingleton<CollaboratorsViewModel>();
        builder.Services.AddSingleton<CompanySelectorViewModel>();
        builder.Services.AddSingleton<OperationsViewModel>();
        builder.Services.AddSingleton<BudgetsViewModel>();
        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddSingleton<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();

        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        DatabaseInitializer.InitializeAsync(context).GetAwaiter().GetResult();

        return app;
    }
}
