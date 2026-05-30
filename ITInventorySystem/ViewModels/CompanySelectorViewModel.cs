using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;

namespace ITInventorySystem.ViewModels;

public partial class CompanySelectorViewModel : BaseViewModel
{
    private readonly ICompanyService _companyService;
    private readonly IDialogService _dialogService;

    // Raised when the user confirms a company selection
    public event EventHandler<Company>? CompanySelected;

    [ObservableProperty]
    private ObservableCollection<Company> companies = [];

    [ObservableProperty]
    private Company? selectedCompany;

    // New-company inline form
    [ObservableProperty]
    private bool isAddingCompany;

    [ObservableProperty]
    private string newCompanyName = string.Empty;

    [ObservableProperty]
    private string newCompanyCode = string.Empty;

    public CompanySelectorViewModel(ICompanyService companyService, IDialogService dialogService)
    {
        _companyService = companyService;
        _dialogService = dialogService;
        Title = "Seleccionar empresa";
    }

    [RelayCommand]
    public async Task LoadCompanies()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Cargando empresas...";
            var list = await _companyService.GetAllAsync().ConfigureAwait(false);
            Companies.Clear();
            foreach (var c in list)
                Companies.Add(c);

            // Auto-select first company (or previously selected one)
            if (SelectedCompany == null && Companies.Count > 0)
                SelectedCompany = Companies[0];

            StatusMessage = Companies.Count == 0
                ? "No se encontraron empresas. Usa 'Agregar empresa' para crear una."
                : $"{Companies.Count} empresa(s) disponibles.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error", $"No se pudieron cargar las empresas: {ex.Message}").ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public void SelectCompany()
    {
        if (SelectedCompany == null)
        {
            StatusMessage = "Primero selecciona una empresa.";
            return;
        }
        CompanySelected?.Invoke(this, SelectedCompany);
    }

    [RelayCommand]
    public void ShowAddCompanyForm()
    {
        NewCompanyName = string.Empty;
        NewCompanyCode = string.Empty;
        IsAddingCompany = true;
    }

    [RelayCommand]
    public void CancelAddCompany()
    {
        IsAddingCompany = false;
        NewCompanyName = string.Empty;
        NewCompanyCode = string.Empty;
    }

    [RelayCommand]
    public async Task ConfirmAddCompany()
    {
        if (string.IsNullOrWhiteSpace(NewCompanyName))
        {
            StatusMessage = "El nombre de la empresa es obligatorio.";
            return;
        }
        if (string.IsNullOrWhiteSpace(NewCompanyCode))
        {
            NewCompanyCode = $"COMP{DateTime.UtcNow.Ticks % 10000:D4}";
        }

        var newCompany = new Company
        {
            Name = NewCompanyName.Trim(),
            Code = NewCompanyCode.Trim().ToUpperInvariant(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            IsBusy = true;
            await _companyService.AddAsync(newCompany).ConfigureAwait(false);
            IsAddingCompany = false;
            await LoadCompaniesCommand.ExecuteAsync(null).ConfigureAwait(false);
            SelectedCompany = Companies.FirstOrDefault(c => c.Code == newCompany.Code);
            StatusMessage = $"Empresa '{newCompany.Name}' creada.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error", $"No se pudo crear la empresa: {ex.Message}").ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task DeleteCompany()
    {
        if (SelectedCompany == null) return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Confirmar eliminación",
            $"¿Eliminar la empresa '{SelectedCompany.Name}'?\n\nTodos los activos y datos relacionados se eliminarán permanentemente.")
            .ConfigureAwait(false);

        if (!confirm) return;

        try
        {
            IsBusy = true;
            await _companyService.DeleteAsync(SelectedCompany.Id).ConfigureAwait(false);
            SelectedCompany = null;
            await LoadCompaniesCommand.ExecuteAsync(null).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error", $"No se pudo eliminar la empresa: {ex.Message}").ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
