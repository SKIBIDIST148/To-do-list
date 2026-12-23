using System.Windows;

namespace WpfApp2.Services;

/// <summary>Abstraction over message boxes so view-model logic can be tested without UI.</summary>
public interface IDialogService
{
    void ShowInfo(string message, string title);
    void ShowWarning(string message, string title);
    bool Confirm(string message, string title);
}

/// <summary>Default dialog service that shows WPF message boxes.</summary>
public sealed class MessageBoxDialogService : IDialogService
{
    public void ShowInfo(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowWarning(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public bool Confirm(string message, string title) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
