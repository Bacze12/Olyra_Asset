using System.Globalization;
using System.IO;
using System.Windows;
using ITInventorySystem.Data;
using ITInventorySystem.Repositories;
using ITInventorySystem.Repositories.Interfaces;
using ITInventorySystem.Services;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels;
using ITInventorySystem.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace ITInventorySystem;

public partial class App : Application
{
    private IServiceProvider? _serviceProvider;

    public App()
    {
        InitializeComponent();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var culture = new CultureInfo("es-CL");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        try
        {
            var services = new ServiceCollection();

            var logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ITInventorySystem",
                "logs",
                "app-.txt");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
                .CreateLogger();

            services.AddLogging(builder =>
            {
                builder.AddSerilog();
            });

            services.AddDbContext<AppDbContext>(options =>
            {
                var appDataPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ITInventorySystem");
                var dbPath = Path.Combine(appDataPath, "itinventory.db");
                options.UseSqlite($"Data Source={dbPath}");
            });

            services.AddScoped<IAssetRepository, AssetRepository>();
            services.AddScoped<ICompanyRepository, CompanyRepository>();
            services.AddScoped<IEmployeeRepository, EmployeeRepository>();
            services.AddScoped<IDepartmentRepository, DepartmentRepository>();
            services.AddScoped<ISiteRepository, SiteRepository>();
            services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();

            services.AddScoped<IAssetService, AssetService>();
            services.AddScoped<ICompanyService, CompanyService>();
            services.AddScoped<IExportService, ExportService>();
            services.AddScoped<ICollaboratorService, CollaboratorService>();
            services.AddScoped<IOperationsService, OperationsService>();
            services.AddScoped<IBudgetService, BudgetService>();
            services.AddScoped<IAuditService, AuditService>();
            services.AddScoped<ICorporateDashboardService, CorporateDashboardService>();
            services.AddScoped<ISyncBridgeService, DesktopSyncBridgeService>();
            services.AddScoped<IDatabaseBackupService, DatabaseBackupService>();
            services.AddSingleton<IFileLauncherService, DesktopFileLauncherService>();
            services.AddSingleton<ILabelPrintService, LabelPrintService>();
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddScoped<IDialogService, DialogService>();

            services.AddSingleton<CorporateDashboardViewModel>();
            services.AddSingleton<DashboardViewModel>();
            services.AddSingleton<AssetDetailViewModel>();
            services.AddSingleton<AssetListViewModel>();
            services.AddSingleton<CollaboratorsViewModel>();
            services.AddSingleton<CompanySelectorViewModel>();
            services.AddSingleton<OperationsViewModel>();
            services.AddSingleton<BudgetsViewModel>();
            services.AddSingleton<MainViewModel>();

            services.AddTransient<CorporateDashboardView>();
            services.AddTransient<DashboardView>();
            services.AddTransient<AssetListView>();
            services.AddTransient<CollaboratorsView>();
            services.AddTransient<AssetDetailView>();
            services.AddTransient<CompanySelectorView>();
            services.AddTransient<OperationsView>();
            services.AddTransient<BudgetsView>();

            _serviceProvider = services.BuildServiceProvider();

            using (var scope = _serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await DatabaseInitializer.InitializeAsync(context).ConfigureAwait(false);
            }

            var mainWindow = new MainWindow();
            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
            mainWindow.DataContext = mainViewModel;
            mainWindow.Show();

            await mainViewModel.InitializeCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unhandled startup exception");
            MessageBox.Show(BuildStartupErrorMessage(ex), "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }

    private static string BuildStartupErrorMessage(Exception exception)
    {
        var messages = new List<string>();
        var current = exception;
        var depth = 0;

        while (current is not null && depth < 5)
        {
            messages.Add(depth == 0
                ? $"Startup error: {current.Message}"
                : $"Inner error {depth}: {current.Message}");

            current = current.InnerException;
            depth++;
        }

        return string.Join(Environment.NewLine + Environment.NewLine, messages);
    }
}
