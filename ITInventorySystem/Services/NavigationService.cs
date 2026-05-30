using ITInventorySystem.Services.Interfaces;
using NavigationArgs = ITInventorySystem.Services.Interfaces.NavigationEventArgs;

namespace ITInventorySystem.Services;

public class NavigationService : INavigationService
{
    private readonly Stack<object> _navigationStack = new();
    private object? _currentViewModel;

    public object? CurrentViewModel => _currentViewModel;

    public event EventHandler<NavigationArgs>? NavigationChanged;

    public void Navigate(object viewModel)
    {
        if (_currentViewModel != null)
        {
            _navigationStack.Push(_currentViewModel);
        }

        _currentViewModel = viewModel;
        OnNavigationChanged(viewModel);
    }

    public void GoBack()
    {
        if (_navigationStack.Count > 0)
        {
            _currentViewModel = _navigationStack.Pop();
            OnNavigationChanged(_currentViewModel!);
        }
    }

    private void OnNavigationChanged(object viewModel)
    {
        NavigationChanged?.Invoke(this, new NavigationArgs { ViewModel = viewModel });
    }
}
