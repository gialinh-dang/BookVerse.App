using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using BookVerse.App.ViewModels;

namespace BookVerse.App.Views;

/// <summary>
/// PasswordBox.Password är ingen beroendeegenskap och kan inte bindas.
/// Därför synkas lösenordet här mellan PasswordBox och LoginViewModel.Password.
/// </summary>
public partial class LoginView : UserControl
{
    private bool _syncing;

    public LoginView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => UserBox.Focus();
    }

    private LoginViewModel? ViewModel => DataContext as LoginViewModel;

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is LoginViewModel oldVm) oldVm.PropertyChanged -= ViewModel_PropertyChanged;
        if (e.NewValue is LoginViewModel newVm)
        {
            newVm.PropertyChanged += ViewModel_PropertyChanged;
            PasswordBox.Password = newVm.Password;
        }
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_syncing || ViewModel is null) return;
        _syncing = true;
        ViewModel.Password = PasswordBox.Password;
        _syncing = false;
    }

    /// <summary>När lösenordet ändras i ViewModel (synlig textruta eller Reset) uppdateras PasswordBox.</summary>
    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(LoginViewModel.Password) || _syncing || ViewModel is null) return;
        if (PasswordBox.Password == ViewModel.Password) return;
        _syncing = true;
        PasswordBox.Password = ViewModel.Password;
        _syncing = false;
    }
}
