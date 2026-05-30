using System.Windows.Controls;

namespace ITInventorySystem.Views;

public partial class DashboardView : UserControl
{
    // DataContext is set automatically by the DataTemplate in App.xaml
    // (the ContentControl's Content IS the DashboardViewModel, so WPF
    //  sets the UserControl's DataContext to it when the template is applied)
    public DashboardView()
    {
        InitializeComponent();
    }
}
