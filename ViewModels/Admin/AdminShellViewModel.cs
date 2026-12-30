using System.Windows.Input;
using BookVerse.App.Commands;

namespace BookVerse.App.ViewModels;

/// <summary>
/// DEL 2 – Administrationens skal: sidomeny med sex sidor.
/// Översikt, Bokhantering, Lager, Ordrar, Kunder och Försäljningsrapport.
/// </summary>
public class AdminShellViewModel : ObservableObject
{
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

    public ICommand NavigateCommand { get; }
    public ICommand BackToStoreCommand { get; }

    public AdminShellViewModel(MainViewModel main)
    {
        _main = main;
        _currentPage = Dashboard;
        NavigateCommand = new RelayCommand(p => Navigate(p as string));
        BackToStoreCommand = new RelayCommand(() => _main.ShowStore());
    }

    public void Navigate(string? page)
    {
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
}
