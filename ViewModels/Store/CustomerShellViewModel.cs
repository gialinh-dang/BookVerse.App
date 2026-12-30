using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;

namespace BookVerse.App.ViewModels;

/// <summary>
/// DEL 1 – Kundbutikens skal: toppmeny, sökruta, varukorg och inloggad kund.
/// Sidor: Startsida, Boksamling, Bokdetaljer, Varukorg och Mitt konto.
/// </summary>
public class CustomerShellViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private PageViewModel _currentPage;
    private Kund? _currentCustomer;
    private string _searchText = string.Empty;

    public ShoppingCart Cart { get; } = new();

    public HomeViewModel Home { get; }
    public CollectionViewModel Collection { get; }
    public BookDetailsViewModel Details { get; }
    public CartViewModel CartPage { get; }
    public AccountViewModel Account { get; }

    public PageViewModel CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetProperty(ref _currentPage, value)) OnPropertyChanged(nameof(ActivePage));
        }
    }

    /// <summary>Namnet på aktiv sida – används för att markera menyknappen.</summary>
    public string ActivePage => CurrentPage switch
    {
        CollectionViewModel or BookDetailsViewModel => "Collection",
        CartViewModel => "Cart",
        AccountViewModel => "Account",
        _ => "Home"
    };

    public Kund? CurrentCustomer
    {
        get => _currentCustomer;
        set
        {
            if (SetProperty(ref _currentCustomer, value))
            {
                OnPropertyChanged(nameof(IsLoggedIn));
                OnPropertyChanged(nameof(AccountLabel));
            }
        }
    }

    public bool IsLoggedIn => CurrentCustomer is not null;
    public string AccountLabel => CurrentCustomer is null ? "Logga in" : CurrentCustomer.Fornamn;

    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand OpenAdminCommand { get; }

    public CustomerShellViewModel(MainViewModel main)
    {
        _main = main;
        Home = new HomeViewModel(this);
        Collection = new CollectionViewModel(this);
        Details = new BookDetailsViewModel(this);
        CartPage = new CartViewModel(this);
        Account = new AccountViewModel(this);
        _currentPage = Home;

        NavigateCommand = new RelayCommand(p => Navigate(p as string));
        SearchCommand = new RelayCommand(() => ShowCollection(SearchText, null));
        OpenAdminCommand = new RelayCommand(() => _main.ShowAdmin());
    }

    public void Navigate(string? page)
    {
        CurrentPage = page switch
        {
            "Collection" => Collection,
            "Cart" => CartPage,
            "Account" => Account,
            "Details" => Details,
            _ => Home
        };
        _ = CurrentPage.LoadAsync();
    }

    public void OpenBook(string isbn)
    {
        Details.Isbn = isbn;
        CurrentPage = Details;
        _ = Details.LoadAsync();
    }

    public void ShowCollection(string? search, string? kategori)
    {
        Collection.PresetFilter(search, kategori);
        CurrentPage = Collection;
        _ = Collection.LoadAsync();
    }
}
