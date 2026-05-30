namespace ITInventorySystem.Services.Interfaces;

public interface INavigationService
{
    void Navigate(object viewModel);
    void GoBack();
    object? CurrentViewModel { get; }
    event EventHandler<NavigationEventArgs>? NavigationChanged;
}

public class NavigationEventArgs : EventArgs
{
    public required object ViewModel { get; set; }
}
