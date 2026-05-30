using System.Windows;
using ITInventorySystem.Services.Interfaces;
using Microsoft.Win32;

namespace ITInventorySystem.Services;

/// <summary>
/// WPF dialog service. All UI operations are dispatched to the STA UI thread via
/// Application.Current.Dispatcher to avoid cross-thread exceptions.
/// </summary>
public class DialogService : IDialogService
{
    public Task ShowMessageAsync(string title, string message)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }).Task;
    }

    public Task<bool> ShowConfirmAsync(string title, string message)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            var result = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            return result == MessageBoxResult.Yes;
        }).Task;
    }

    public Task ShowErrorAsync(string title, string message)
    {
        return Application.Current.Dispatcher.InvokeAsync(() =>
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }).Task;
    }

    public Task<string?> ShowSaveFileDialogAsync(string filter = "All files (*.*)|*.*", string defaultFileName = "")
    {
        return Application.Current.Dispatcher.InvokeAsync<string?>(() =>
        {
            var dialog = new SaveFileDialog
            {
                Filter = filter,
                FileName = defaultFileName
            };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }).Task;
    }

    public Task<string?> ShowOpenFileDialogAsync(string filter = "All files (*.*)|*.*")
    {
        return Application.Current.Dispatcher.InvokeAsync<string?>(() =>
        {
            var dialog = new OpenFileDialog { Filter = filter };
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }).Task;
    }
}
