using System.Collections.ObjectModel;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>
/// DEL 1 – Kundbutikens skal: toppmeny, städer, sökruta, varukorg, inloggad kund och historik.
/// Sidor: Startsida, Boksamling, Stadssidor, Bokdetaljer, Varukorg och Mitt konto.
/// </summary>
public class CustomerShellViewModel : ObservableObject
{
    private const int MaxHistory = 30;

    private readonly MainViewModel _main;
    private readonly LookupService _lookup = new();
    private readonly Stack<PageViewModel> _history = new();
    private readonly Dictionary<string, CityViewModel> _cityPages = new(StringComparer.OrdinalIgnoreCase);

    private PageViewModel _currentPage;
    private Kund? _currentCustomer;
    private string _searchText = string.Empty;

    public ShoppingCart Cart { get; } = new();

    public HomeViewModel Home { get; }
    public CollectionViewModel Collection { get; }
    public BookDetailsViewModel Details { get; }
    public CartViewModel CartPage { get; }
    public AccountViewModel Account { get; }

    /// <summary>Städerna i den övre raden – läses från tabellen Butiker (punkt 02).</summary>
    public ObservableCollection<string> Cities { get; } = new();

    /// <summary>Butiken som kunden senast handlade från på en stadssida – förvalt i kassan.</summary>
    public int? PreferredButikId { get; set; }

    public PageViewModel CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetProperty(ref _currentPage, value)) OnPropertyChanged(nameof(ActivePage));
        }
    }

    /// <summary>Namnet på aktiv sida – används för att markera menyknappen (punkt 03).</summary>
    public string ActivePage => CurrentPage switch
    {
        CityViewModel city => "City:" + city.Stad,
        CollectionViewModel or BookDetailsViewModel => "Collection",
        CartViewModel => "Cart",
        AccountViewModel => "Account",
        _ => "Home"
    };

    /// <summary>Punkt 11: finns det en föregående sida att gå tillbaka till?</summary>
    public bool CanGoBack => _history.Count > 0;

    /// <summary>
    /// Den separata Tillbaka-raden visas inte på startsidan eller stadssidorna
    /// (på stadssidorna ligger länken i sidhuvudet i stället).
    /// </summary>
    public bool ShowBackBar => CanGoBack && CurrentPage is not (HomeViewModel or CityViewModel);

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
    public ICommand OpenCityCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand OpenAdminCommand { get; }
    public ICommand BackCommand { get; }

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
        OpenCityCommand = new RelayCommand(p => { if (p is string stad) OpenCity(stad); });
        SearchCommand = new RelayCommand(() => ShowCollection(SearchText, null));
        OpenAdminCommand = new RelayCommand(() => _main.ShowAdmin());
        BackCommand = new RelayCommand(GoBack, () => CanGoBack);

        _ = LoadCitiesAsync();
    }

    public void Navigate(string? page)
    {
        GoTo(page switch
        {
            "Collection" => Collection,
            "Cart" => CartPage,
            "Account" => Account,
            "Details" => Details,
            _ => Home
        });
    }

    /// <summary>Punkt 02: en egen sida per stad. Sidan återanvänds så att filter och sökning finns kvar.</summary>
    public void OpenCity(string stad)
    {
        if (!_cityPages.TryGetValue(stad, out var page))
        {
            page = new CityViewModel(this, stad);
            _cityPages[stad] = page;
        }
        GoTo(page);
    }

    public void OpenBook(string isbn)
    {
        Details.Isbn = isbn;
        GoTo(Details, forceReload: true);
    }

    public void ShowCollection(string? search, string? kategori)
    {
        Collection.PresetFilter(search, kategori);
        GoTo(Collection);
    }

    /// <summary>
    /// All navigation går hit: föregående sida sparas i historiken (punkt 11).
    /// Sidobjekten återanvänds, så filter och sökord ligger kvar när man går tillbaka.
    /// </summary>
    private void GoTo(PageViewModel page, bool forceReload = false)
    {
        if (!ReferenceEquals(page, CurrentPage) || forceReload)
        {
            if (!ReferenceEquals(page, CurrentPage))
            {
                _history.Push(CurrentPage);
                TrimHistory();
            }
            CurrentPage = page;
            OnPropertyChanged(nameof(CanGoBack));
            OnPropertyChanged(nameof(ShowBackBar));
        }
        _ = CurrentPage.LoadAsync();
    }

    private void GoBack()
    {
        if (_history.Count == 0) return;
        CurrentPage = _history.Pop();
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(ShowBackBar));
        _ = CurrentPage.LoadAsync();
    }

    private void TrimHistory()
    {
        if (_history.Count <= MaxHistory) return;
        var keep = _history.Take(MaxHistory).Reverse().ToList();
        _history.Clear();
        foreach (var p in keep) _history.Push(p);
    }

    private async Task LoadCitiesAsync()
    {
        try
        {
            var butiker = await _lookup.GetButikerAsync();
            Cities.Clear();
            foreach (var stad in butiker.Select(b => b.Stad).Distinct().OrderBy(s => s))
                Cities.Add(stad);
        }
        catch (Exception ex)
        {
            // Startsidan visar själv ett felmeddelande om databasen inte går att nå.
            System.Diagnostics.Debug.WriteLine($"Städerna kunde inte laddas: {ex.Message}");
        }
    }
}
