using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ITInventorySystem.Models;
using ITInventorySystem.Services.Interfaces;
using ITInventorySystem.ViewModels.Base;
using System.IO;

namespace ITInventorySystem.ViewModels;

public partial class BudgetsViewModel : BaseViewModel
{
    private readonly IBudgetService _budgetService;
    private readonly IDialogService _dialogService;
    private readonly IFileLauncherService _fileLauncherService;
    private int _currentCompanyId;
    private int _editingBudgetId;
    private DateTime _editingRequestedAtUtc;

    [ObservableProperty] private ObservableCollection<BudgetRequest> budgetRequests = [];
    [ObservableProperty] private BudgetRequest? selectedBudget;
    [ObservableProperty] private ObservableCollection<BudgetRequestItem> draftItems = [];
    [ObservableProperty] private BudgetRequestItem? selectedDraftItem;
    [ObservableProperty] private ObservableCollection<Vendor> vendors = [];
    [ObservableProperty] private Vendor? selectedVendor;
    [ObservableProperty] private Vendor? selectedReferenceVendor;
    [ObservableProperty] private ObservableCollection<CostCenterAccount> costCenters = [];
    [ObservableProperty] private CostCenterAccount? selectedCostCenter;

    [ObservableProperty] private string budgetTitle = string.Empty;
    [ObservableProperty] private string requestedBy = "Area TI";
    [ObservableProperty] private string? budgetDescription;
    [ObservableProperty] private string? budgetNotes;
    [ObservableProperty] private DateTime? neededBy = DateTime.Today.AddDays(7);
    [ObservableProperty] private BudgetRequestStatus budgetStatus = BudgetRequestStatus.Requested;
    [ObservableProperty] private string currencyCode = "CLP";

    [ObservableProperty] private BudgetItemType itemType = BudgetItemType.Service;
    [ObservableProperty] private string itemDescription = string.Empty;
    [ObservableProperty] private decimal itemQuantity = 1;
    [ObservableProperty] private decimal itemUnitPrice;

    [ObservableProperty] private string newVendorName = string.Empty;
    [ObservableProperty] private string newCostCenterCode = string.Empty;
    [ObservableProperty] private string newCostCenterName = string.Empty;
    [ObservableProperty] private decimal newCostCenterBudget;
    [ObservableProperty] private decimal totalRequestedAmount;
    [ObservableProperty] private decimal totalApprovedAmount;
    [ObservableProperty] private decimal totalAnnualBudget;
    [ObservableProperty] private int pendingBudgetCount;
    [ObservableProperty] private bool isEditingBudget;
    [ObservableProperty] private string optimizationCurrentLicenseName = "Licencia actual";
    [ObservableProperty] private int optimizationCurrentSeatsToRetire;
    [ObservableProperty] private decimal optimizationCurrentMonthlyCostPerSeat;
    [ObservableProperty] private string optimizationReplacementLicenseName = "Licencia objetivo";
    [ObservableProperty] private int optimizationReplacementSeatsToAdd;
    [ObservableProperty] private decimal optimizationReplacementMonthlyCostPerSeat;

    public decimal DraftTotal => DraftItems.Sum(i => i.GetLineTotal());
    public decimal AvailableBudgetBalance => TotalAnnualBudget - TotalApprovedAmount;
    public bool HasBudgetBaseline => TotalAnnualBudget > 0;
    public string BudgetGovernanceTitle => HasBudgetBaseline ? "Bolsa referencial anual" : "Modo sin bolsa anual";
    public string BudgetGovernanceSummary => HasBudgetBaseline
        ? $"Saldo referencial actual: CLP {AvailableBudgetBalance:N0}"
        : "No hay una bolsa anual fija cargada. Usa el modulo para solicitudes, comparativos y aprobaciones individuales.";
    public decimal OptimizationCurrentAnnualCost => OptimizationCurrentSeatsToRetire * OptimizationCurrentMonthlyCostPerSeat * 12;
    public decimal OptimizationReplacementAnnualCost => OptimizationReplacementSeatsToAdd * OptimizationReplacementMonthlyCostPerSeat * 12;
    public decimal OptimizationAnnualDelta => OptimizationReplacementAnnualCost - OptimizationCurrentAnnualCost;
    public string OptimizationDecisionSummary => OptimizationAnnualDelta switch
    {
        < 0 => $"Ahorro anual estimado: CLP {Math.Abs(OptimizationAnnualDelta):N0}.",
        > 0 => $"Incremento anual estimado: CLP {OptimizationAnnualDelta:N0}.",
        _ => "Sin variacion anual estimada."
    };
    public string BudgetFormTitle => IsEditingBudget ? "Editar solicitud seleccionada" : "Nueva solicitud";
    public string SaveBudgetActionLabel => IsEditingBudget ? "Guardar cambios" : "Guardar presupuesto";
    public string EditBudgetActionLabel => IsEditingBudget ? "Editando presupuesto" : "Editar seleccionado";
    public string DeleteBudgetActionLabel => SelectedBudget == null ? "Eliminar seleccionado" : $"Eliminar: {SelectedBudget.Title}";
    public string SelectedBudgetSummary =>
        SelectedBudget == null
            ? "Selecciona un presupuesto para exportar o compartir."
            : $"{SelectedBudget.Title} | {SelectedBudget.CurrencyCode} {SelectedBudget.EstimatedTotal:N0}";
    public DateTime NeededByValue
    {
        get => NeededBy ?? DateTime.Today;
        set => NeededBy = value;
    }

    public BudgetsViewModel(IBudgetService budgetService, IDialogService dialogService, IFileLauncherService fileLauncherService)
    {
        _budgetService = budgetService;
        _dialogService = dialogService;
        _fileLauncherService = fileLauncherService;
        Title = "Presupuestos y compras";
        DraftItems.CollectionChanged += (_, _) => OnPropertyChanged(nameof(DraftTotal));
    }

    public void SetCurrentCompany(int companyId)
    {
        _currentCompanyId = companyId;
    }

    partial void OnNeededByChanged(DateTime? value) => OnPropertyChanged(nameof(NeededByValue));
    partial void OnSelectedBudgetChanged(BudgetRequest? value)
    {
        OnPropertyChanged(nameof(SelectedBudgetSummary));
        OnPropertyChanged(nameof(DeleteBudgetActionLabel));
    }
    partial void OnTotalAnnualBudgetChanged(decimal value)
    {
        OnPropertyChanged(nameof(HasBudgetBaseline));
        OnPropertyChanged(nameof(BudgetGovernanceTitle));
        OnPropertyChanged(nameof(BudgetGovernanceSummary));
    }
    partial void OnIsEditingBudgetChanged(bool value)
    {
        OnPropertyChanged(nameof(BudgetFormTitle));
        OnPropertyChanged(nameof(SaveBudgetActionLabel));
        OnPropertyChanged(nameof(EditBudgetActionLabel));
    }
    partial void OnTotalApprovedAmountChanged(decimal value)
    {
        OnPropertyChanged(nameof(BudgetGovernanceSummary));
    }
    partial void OnOptimizationCurrentSeatsToRetireChanged(int value)
    {
        OnPropertyChanged(nameof(OptimizationCurrentAnnualCost));
        OnPropertyChanged(nameof(OptimizationAnnualDelta));
        OnPropertyChanged(nameof(OptimizationDecisionSummary));
    }
    partial void OnOptimizationCurrentMonthlyCostPerSeatChanged(decimal value)
    {
        OnPropertyChanged(nameof(OptimizationCurrentAnnualCost));
        OnPropertyChanged(nameof(OptimizationAnnualDelta));
        OnPropertyChanged(nameof(OptimizationDecisionSummary));
    }
    partial void OnOptimizationReplacementSeatsToAddChanged(int value)
    {
        OnPropertyChanged(nameof(OptimizationReplacementAnnualCost));
        OnPropertyChanged(nameof(OptimizationAnnualDelta));
        OnPropertyChanged(nameof(OptimizationDecisionSummary));
    }
    partial void OnOptimizationReplacementMonthlyCostPerSeatChanged(decimal value)
    {
        OnPropertyChanged(nameof(OptimizationReplacementAnnualCost));
        OnPropertyChanged(nameof(OptimizationAnnualDelta));
        OnPropertyChanged(nameof(OptimizationDecisionSummary));
    }

    [RelayCommand]
    public async Task LoadData()
    {
        try
        {
            IsBusy = true;
            var previousSelectionId = SelectedBudget?.Id ?? _editingBudgetId;
            BudgetRequests = new ObservableCollection<BudgetRequest>(
                await _budgetService.GetBudgetRequestsAsync(_currentCompanyId).ConfigureAwait(false));
            Vendors = new ObservableCollection<Vendor>(
                await _budgetService.GetVendorsAsync(_currentCompanyId).ConfigureAwait(false));
            CostCenters = new ObservableCollection<CostCenterAccount>(
                await _budgetService.GetCostCentersAsync(_currentCompanyId).ConfigureAwait(false));
            if (previousSelectionId > 0)
            {
                SelectedBudget = BudgetRequests.FirstOrDefault(b => b.Id == previousSelectionId);
            }
            TotalRequestedAmount = BudgetRequests.Sum(b => b.EstimatedTotal);
            TotalApprovedAmount = BudgetRequests
                .Where(b => b.Status is BudgetRequestStatus.Approved or BudgetRequestStatus.Purchased)
                .Sum(b => b.ApprovedTotal ?? b.EstimatedTotal);
            TotalAnnualBudget = CostCenters.Sum(c => c.AnnualBudget);
            PendingBudgetCount = BudgetRequests.Count(b => b.Status is BudgetRequestStatus.Draft or BudgetRequestStatus.Requested);
            OnPropertyChanged(nameof(AvailableBudgetBalance));
            StatusMessage = $"{BudgetRequests.Count} presupuesto(s) cargados.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Error", ex.Message).ConfigureAwait(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public void AddDraftItem()
    {
        if (string.IsNullOrWhiteSpace(ItemDescription) || ItemQuantity <= 0)
            return;

        DraftItems.Add(new BudgetRequestItem
        {
            ItemType = ItemType,
            Description = ItemDescription.Trim(),
            Quantity = ItemQuantity,
            UnitPrice = ItemUnitPrice
        });

        ItemDescription = string.Empty;
        ItemQuantity = 1;
        ItemUnitPrice = 0;
        ItemType = BudgetItemType.Service;
        OnPropertyChanged(nameof(DraftTotal));
    }

    [RelayCommand]
    public void RemoveDraftItem()
    {
        if (SelectedDraftItem == null)
            return;

        DraftItems.Remove(SelectedDraftItem);
        SelectedDraftItem = null;
        OnPropertyChanged(nameof(DraftTotal));
    }

    [RelayCommand]
    public void SelectBudget(BudgetRequest? budget)
    {
        if (budget == null)
            return;

        SelectedBudget = budget;
        StatusMessage = $"Seleccionado: {budget.Title}";
    }

    [RelayCommand]
    public void EditSelectedBudget()
    {
        if (SelectedBudget == null)
            return;

        _editingBudgetId = SelectedBudget.Id;
        _editingRequestedAtUtc = SelectedBudget.RequestedAt;
        IsEditingBudget = true;
        BudgetTitle = SelectedBudget.Title;
        RequestedBy = SelectedBudget.RequestedBy;
        BudgetDescription = SelectedBudget.Description;
        BudgetNotes = SelectedBudget.Notes;
        NeededBy = SelectedBudget.NeededBy;
        BudgetStatus = SelectedBudget.Status;
        CurrencyCode = SelectedBudget.CurrencyCode;
        SelectedVendor = Vendors.FirstOrDefault(v => v.Id == SelectedBudget.VendorId);
        SelectedReferenceVendor = Vendors.FirstOrDefault(v => v.Id == SelectedBudget.SecondaryVendorId);
        SelectedCostCenter = CostCenters.FirstOrDefault(c => c.Id == SelectedBudget.CostCenterAccountId);
        DraftItems = new ObservableCollection<BudgetRequestItem>(SelectedBudget.Items.Select(i => new BudgetRequestItem
        {
            ItemType = i.ItemType,
            Description = i.Description,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            Notes = i.Notes
        }));
        DraftItems.CollectionChanged += (_, _) => OnPropertyChanged(nameof(DraftTotal));
        SelectedDraftItem = null;
        OnPropertyChanged(nameof(DraftTotal));
        StatusMessage = $"Editando: {SelectedBudget.Title}";
    }

    [RelayCommand]
    public async Task DeleteSelectedBudget()
    {
        if (SelectedBudget == null)
            return;

        var confirm = await _dialogService.ShowConfirmAsync(
            "Eliminar presupuesto",
            $"Se eliminara la solicitud '{SelectedBudget.Title}'. Esta accion no se puede deshacer.")
            .ConfigureAwait(false);

        if (!confirm)
            return;

        await _budgetService.DeleteBudgetRequestAsync(SelectedBudget.Id).ConfigureAwait(false);
        if (_editingBudgetId == SelectedBudget.Id)
        {
            ClearForm();
        }

        SelectedBudget = null;
        await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        StatusMessage = "Presupuesto eliminado.";
    }

    [RelayCommand]
    public void CancelBudgetEdit()
    {
        ClearForm();
        StatusMessage = "Edicion cancelada.";
    }

    [RelayCommand]
    public async Task SaveBudgetRequest()
    {
        if (string.IsNullOrWhiteSpace(BudgetTitle))
        {
            await _dialogService.ShowErrorAsync("Validacion", "El titulo del presupuesto es obligatorio.").ConfigureAwait(false);
            return;
        }

        if (DraftItems.Count == 0)
        {
            await _dialogService.ShowErrorAsync("Validacion", "Debes agregar al menos un item.").ConfigureAwait(false);
            return;
        }

        var request = new BudgetRequest
        {
            Id = _editingBudgetId,
            CompanyId = _currentCompanyId,
            VendorId = SelectedVendor?.Id,
            SecondaryVendorId = SelectedReferenceVendor?.Id,
            CostCenterAccountId = SelectedCostCenter?.Id,
            Title = BudgetTitle.Trim(),
            RequestedBy = RequestedBy.Trim(),
            Description = BudgetDescription?.Trim(),
            RequestedAt = _editingRequestedAtUtc == default ? DateTime.UtcNow : _editingRequestedAtUtc,
            NeededBy = NeededBy,
            Status = BudgetStatus,
            CurrencyCode = CurrencyCode.Trim().ToUpperInvariant(),
            Notes = BudgetNotes?.Trim(),
            Items = DraftItems.Select(i => new BudgetRequestItem
            {
                ItemType = i.ItemType,
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Notes = i.Notes
            }).ToList()
        };

        var saved = await _budgetService.SaveBudgetRequestAsync(request).ConfigureAwait(false);
        await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        SelectedBudget = BudgetRequests.FirstOrDefault(b => b.Id == saved.Id);
        var savedTitle = saved.Title;
        ClearForm();
        StatusMessage = $"Presupuesto guardado: {savedTitle}. Se actualizo la lista y quedo seleccionado.";
    }

    [RelayCommand]
    public async Task SaveVendor()
    {
        if (string.IsNullOrWhiteSpace(NewVendorName))
            return;

        await _budgetService.SaveVendorAsync(new Vendor
        {
            CompanyId = _currentCompanyId,
            Name = NewVendorName.Trim(),
            IsPreferred = false
        }).ConfigureAwait(false);

        NewVendorName = string.Empty;
        await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        StatusMessage = "Proveedor guardado.";
    }

    [RelayCommand]
    public async Task SaveCostCenter()
    {
        if (string.IsNullOrWhiteSpace(NewCostCenterCode) || string.IsNullOrWhiteSpace(NewCostCenterName))
            return;

        await _budgetService.SaveCostCenterAsync(new CostCenterAccount
        {
            CompanyId = _currentCompanyId,
            Code = NewCostCenterCode.Trim().ToUpperInvariant(),
            Name = NewCostCenterName.Trim(),
            AnnualBudget = NewCostCenterBudget
        }).ConfigureAwait(false);

        NewCostCenterCode = string.Empty;
        NewCostCenterName = string.Empty;
        NewCostCenterBudget = 0;
        await LoadDataCommand.ExecuteAsync(null).ConfigureAwait(false);
        StatusMessage = "Centro de costo guardado.";
    }

    [RelayCommand]
    public async Task ExportSelectedBudget()
    {
        try
        {
            if (SelectedBudget == null)
                return;

            var defaultName = $"{SelectedBudget.Title.Replace(' ', '-')}.html";
            var path = await _dialogService.ShowSaveFileDialogAsync("Archivo HTML (*.html)|*.html", defaultName).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(path))
                return;

            await _budgetService.ExportBudgetRequestHtmlAsync(SelectedBudget.Id, path).ConfigureAwait(false);
            StatusMessage = "Presupuesto exportado a HTML.";
            await _dialogService.ShowMessageAsync("Exportacion HTML", $"Se genero el archivo en:\n{path}").ConfigureAwait(false);
        }
        catch (NotSupportedException ex)
        {
            await _dialogService.ShowMessageAsync("Exportacion", ex.Message).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Exportacion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task ExportSelectedBudgetPdf()
    {
        try
        {
            if (SelectedBudget == null)
                return;

            var defaultName = $"{SelectedBudget.Title.Replace(' ', '-')}.pdf";
            var path = await _dialogService.ShowSaveFileDialogAsync("Archivo PDF (*.pdf)|*.pdf", defaultName).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(path))
                return;

            await _budgetService.ExportBudgetRequestPdfAsync(SelectedBudget.Id, path).ConfigureAwait(false);
            StatusMessage = "Presupuesto exportado a PDF.";
            await _dialogService.ShowMessageAsync("Exportacion PDF", $"Se genero el archivo en:\n{path}").ConfigureAwait(false);
        }
        catch (NotSupportedException ex)
        {
            await _dialogService.ShowMessageAsync("Exportacion PDF", ex.Message).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Exportacion PDF", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task PrintSelectedBudget()
    {
        try
        {
            if (SelectedBudget == null)
                return;

            await _budgetService.PrintBudgetRequestAsync(SelectedBudget.Id).ConfigureAwait(false);
            StatusMessage = "Presupuesto enviado a impresion.";
        }
        catch (NotSupportedException ex)
        {
            await _dialogService.ShowMessageAsync("Compartir documento", ex.Message).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Impresion", ex.Message).ConfigureAwait(false);
        }
    }

    [RelayCommand]
    public async Task PreviewSelectedBudget()
    {
        try
        {
            if (SelectedBudget == null)
                return;

            var fileName = SanitizeFileName($"{SelectedBudget.Title}-preview.html");
            var path = Path.Combine(Path.GetTempPath(), fileName);
            await _budgetService.ExportBudgetRequestHtmlAsync(SelectedBudget.Id, path).ConfigureAwait(false);
            await _fileLauncherService.OpenAsync(path).ConfigureAwait(false);
            StatusMessage = "Previsualizacion abierta en el visor del sistema.";
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync("Previsualizacion", ex.Message).ConfigureAwait(false);
        }
    }

    private void ClearForm()
    {
        _editingBudgetId = 0;
        _editingRequestedAtUtc = default;
        IsEditingBudget = false;
        DraftItems = new ObservableCollection<BudgetRequestItem>();
        DraftItems.CollectionChanged += (_, _) => OnPropertyChanged(nameof(DraftTotal));
        SelectedDraftItem = null;
        BudgetTitle = string.Empty;
        RequestedBy = "Area TI";
        BudgetDescription = null;
        BudgetNotes = null;
        SelectedVendor = null;
        SelectedReferenceVendor = null;
        SelectedCostCenter = null;
        NeededBy = DateTime.Today.AddDays(7);
        BudgetStatus = BudgetRequestStatus.Requested;
        CurrencyCode = "CLP";
        ItemType = BudgetItemType.Service;
        ItemDescription = string.Empty;
        ItemQuantity = 1;
        ItemUnitPrice = 0;
        OnPropertyChanged(nameof(DraftTotal));
    }

    private static string SanitizeFileName(string value)
    {
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(invalidChar, '-');
        }

        return value;
    }
}
