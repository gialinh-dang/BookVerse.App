using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>
/// Inloggning för personal och administratörer (punkt 01).
/// Visas i stället för administrationen så länge ingen är inloggad.
/// </summary>
public class LoginViewModel : PageViewModel
{
    private readonly MainViewModel _main;
    private readonly AuthService _auth = new();

    private string _anvandare = string.Empty;
    private string _password = string.Empty;
    private bool _showPassword;
    private string _errorMessage = string.Empty;

    public override string Title => "Personalinloggning";
    public override string Subtitle => "Endast för BookVerse personal";

    public string Anvandare { get => _anvandare; set => SetProperty(ref _anvandare, value); }

    /// <summary>Sätts från vyn (PasswordBox kan inte bindas direkt av säkerhetsskäl).</summary>
    public string Password { get => _password; set => SetProperty(ref _password, value); }

    public bool ShowPassword { get => _showPassword; set => SetProperty(ref _showPassword, value); }

    public string ErrorMessage { get => _errorMessage; private set => SetProperty(ref _errorMessage, value); }

    public ICommand LoginCommand { get; }
    public ICommand CancelCommand { get; }

    public LoginViewModel(MainViewModel main)
    {
        _main = main;
        LoginCommand = new AsyncRelayCommand(LoginAsync, () => !IsBusy);
        CancelCommand = new RelayCommand(() => _main.ShowStore());
    }

    public override Task LoadAsync() => Task.CompletedTask;

    /// <summary>Tömmer formuläret varje gång inloggningen visas.</summary>
    public void Reset()
    {
        Password = string.Empty;
        ShowPassword = false;
        ErrorMessage = string.Empty;
    }

    private async Task LoginAsync()
    {
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Anvandare))
        {
            ErrorMessage = "Ange användarnamn eller Personal-ID.";
            return;
        }
        if (string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Ange lösenord.";
            return;
        }

        StaffSession? session = null;
        await RunBusyAsync(async () => session = await _auth.LoginAsync(Anvandare, Password));

        if (session is null)
        {
            ErrorMessage = "Fel användarnamn, Personal-ID eller lösenord.";
            Password = string.Empty;
            return;
        }

        Reset();
        _main.SignIn(session);
    }
}
