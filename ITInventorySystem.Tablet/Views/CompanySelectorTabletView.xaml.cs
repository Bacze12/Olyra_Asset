using ITInventorySystem.Models;
using ITInventorySystem.ViewModels;

namespace ITInventorySystem.Tablet.Views;

public partial class CompanySelectorTabletView : ContentView
{
    public CompanySelectorTabletView()
    {
        InitializeComponent();
    }

    private void OnCompaniesSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (BindingContext is not CompanySelectorViewModel viewModel)
        {
            return;
        }

        viewModel.SelectedCompany = e.CurrentSelection.FirstOrDefault() as Company;
    }

}
