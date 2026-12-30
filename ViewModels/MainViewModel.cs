using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>
/// Huvudfönstret visar kundbutiken (Del 1), inloggningen eller administrationen (Del 2).
/// Administrationen går bara att nå när en anställd är inloggad (punkt 01).
/// </summary>
public class MainViewModel : ObservableObject
{
    private ObservableObject _currentShell;
    private StaffSession? _session;

    public CustomerShellViewModel Store { get; }
    public AdminShellViewModel Admin { get; }
    public LoginViewModel Login { get; }

    public ObservableObject CurrentShell
    {
        get => _currentShell;
        private set => SetProperty(ref _currentShell, value);
    }

    /// <summary>Inloggad anställd, eller null.</summary>
    public StaffSession? Session
    {
        get => _session;
        private set => SetProperty(ref _session, value);
    }

    public MainViewModel()
    {
        Store = new CustomerShellViewModel(this);
        Admin = new AdminShellViewModel(this);
        Login = new LoginViewModel(this);
        _currentShell = Store; // appen startar i butiken
    }

    public Task InitializeAsync() => Store.CurrentPage.LoadAsync();

    /// <summary>"Personal &amp; administration": inloggning först om ingen är inloggad.</summary>
    public void ShowAdmin()
    {
        if (Session is null)
        {
            ShowLogin();
            return;
        }
        CurrentShell = Admin;
        Admin.Navigate("Dashboard");
    }

    public void ShowLogin()
    {
        Login.Reset();
        CurrentShell = Login;
    }

    public void SignIn(StaffSession session)
    {
        Session = session;
        Admin.OnSessionChanged();
        ShowAdmin();
    }

    public void SignOut()
    {
        Session = null;
        Admin.OnSessionChanged();
        ShowStore();
    }

    public void ShowStore()
    {
        CurrentShell = Store;
        _ = Store.CurrentPage.LoadAsync();
    }
}
