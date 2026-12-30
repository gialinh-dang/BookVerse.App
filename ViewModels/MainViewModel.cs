namespace BookVerse.App.ViewModels;

/// <summary>
/// Huvudfönstret visar antingen kundbutiken (Del 1) eller administrationen (Del 2).
/// </summary>
public class MainViewModel : ObservableObject
{
    private ObservableObject _currentShell;

    public CustomerShellViewModel Store { get; }
    public AdminShellViewModel Admin { get; }

    public ObservableObject CurrentShell
    {
        get => _currentShell;
        private set => SetProperty(ref _currentShell, value);
    }

    public MainViewModel()
    {
        Store = new CustomerShellViewModel(this);
        Admin = new AdminShellViewModel(this);
        _currentShell = Store; // appen startar i butiken
    }

    public Task InitializeAsync() => Store.CurrentPage.LoadAsync();

    public void ShowAdmin()
    {
        CurrentShell = Admin;
        Admin.Navigate("Dashboard");
    }

    public void ShowStore()
    {
        CurrentShell = Store;
        _ = Store.CurrentPage.LoadAsync();
    }
}
