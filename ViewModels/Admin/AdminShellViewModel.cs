using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>
/// DEL 2 – Administrationens skal: sidomeny, inloggad anställd och behörigheter (punkt 01).
/// Personal:       Översikt, Lager, Ordrar, Kunder
/// Administratör:  allt ovan + Bokhantering och Försäljningsrapport
/// </summary>
public class AdminShellViewModel : ObservableObject
{
    private static readonly string[] AdminOnlyPages = { "Books", "Report" };

    private readonly MainViewModel _main;
    private PageViewModel _currentPage;

    public DashboardViewModel Dashboard { get; } = new();
    public BookManagementViewModel Books { get; } = new();
    public InventoryViewModel Inventory { get; } = new();
    public OrdersViewModel Orders { get; } = new();
    public CustomersViewModel Customers { get; } = new();
    public SalesReportViewModel Report { get; } = new();

    public PageViewModel CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public StaffSession? Session => _main.Session;
    public bool IsAdmin => Session?.IsAdmin == true;
    public string UserName => Session?.Namn ?? string.Empty;
    public string RoleText => Session is null ? string.Empty : $"{Session.Roll} · {Session.Befattning}";
    public string StoreText => Session?.Butik ?? "Alla butiker";

    public ICommand NavigateCommand { get; }
    public ICommand BackToStoreCommand { get; }
    public ICommand LogoutCommand { get; }

    public AdminShellViewModel(MainViewModel main)
    {
        _main = main;
        _currentPage = Dashboard;
        NavigateCommand = new RelayCommand(p => Navigate(p as string));
        BackToStoreCommand = new RelayCommand(() => _main.ShowStore());
        LogoutCommand = new RelayCommand(Logout);
    }

    /// <summary>Anropas av MainViewModel vid in- och utloggning så att menyn uppdateras.</summary>
    public void OnSessionChanged()
    {
        OnPropertyChanged(nameof(Session));
        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(UserName));
        OnPropertyChanged(nameof(RoleText));
        OnPropertyChanged(nameof(StoreText));
        CurrentPage = Dashboard;
    }

    public void Navigate(string? page)
    {
        // Skydd: ingen sida visas utan inloggning, även om kommandot anropas direkt.
        if (Session is null)
        {
            _main.ShowLogin();
            return;
        }

        if (page is not null && AdminOnlyPages.Contains(page) && !IsAdmin)
        {
            DialogService.ShowInfo("Den här sidan är bara tillgänglig för administratörer.", "Behörighet saknas");
            return;
        }

        CurrentPage = page switch
        {
            "Books" => Books,
            "Inventory" => Inventory,
            "Orders" => Orders,
            "Customers" => Customers,
            "Report" => Report,
            _ => Dashboard
        };
        // Data laddas om asynkront varje gång sidan visas (fel fångas i PageViewModel.RunBusyAsync).
        _ = CurrentPage.LoadAsync();
    }

    private void Logout()
    {
        if (!DialogService.Confirm($"Vill du logga ut {UserName}?", "Logga ut")) return;
        _main.SignOut();
    }
}
