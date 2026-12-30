using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>
/// Punkt 02: en egen sida för varje stad (Göteborg, Stockholm, Malmö).
/// Visar butikens kontaktuppgifter och böckerna i just den butikens lager (LagerSaldo).
/// </summary>
public class CityViewModel : StorePageViewModel
{
    public const string AllCategories = "Alla kategorier";

    private readonly CatalogService _catalog = new();
    private readonly LookupService _lookup = new();

    private Butik? _butik;
    private string _searchText = string.Empty;
    private string _selectedCategory = AllCategories;
    private bool _onlyInStock;
    private string _selectedSort = "Titel A–Ö";

    public CityViewModel(CustomerShellViewModel shell, string stad) : base(shell)
    {
        Stad = stad;
        BooksView = CollectionViewSource.GetDefaultView(Books);
        BooksView.Filter = Filter;
        ApplySort();
        ClearFiltersCommand = new RelayCommand(ClearFilters);
    }

    public string Stad { get; }
    public override string Title => $"BookVerse {Stad}";
    public override string Subtitle => "Bokhandeln i " + Stad;

    public Butik? Butik { get => _butik; private set => SetProperty(ref _butik, value); }

    public ObservableCollection<BookCard> Books { get; } = new();
    public ICollectionView BooksView { get; }
    public ObservableCollection<string> Categories { get; } = new() { AllCategories };
    public IReadOnlyList<string> SortOptions { get; } =
        new[] { "Titel A–Ö", "Pris lägst först", "Pris högst först", "Flest i lager" };

    public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) Refresh(); } }
    public string SelectedCategory { get => _selectedCategory; set { if (SetProperty(ref _selectedCategory, value ?? AllCategories)) Refresh(); } }
    public bool OnlyInStock { get => _onlyInStock; set { if (SetProperty(ref _onlyInStock, value)) Refresh(); } }
    public string SelectedSort { get => _selectedSort; set { if (SetProperty(ref _selectedSort, value)) ApplySort(); } }

    public int ResultCount => BooksView.Cast<object>().Count();
    public int AntalTitlar => Books.Count(b => b.FinnsILager);
    public int AntalExemplar => Books.Sum(b => b.ILager);

    public ICommand ClearFiltersCommand { get; }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var butiker = await _lookup.GetButikerAsync();
        Butik = butiker.FirstOrDefault(b => string.Equals(b.Stad, Stad, StringComparison.OrdinalIgnoreCase));

        Books.Clear();
        if (Butik is null)
        {
            ShowStatus($"Det finns ingen butik i {Stad} i databasen.");
            Refresh();
            return;
        }

        foreach (var card in await _catalog.GetCardsForStoreAsync(Butik.Id))
            Books.Add(card);

        foreach (var k in Books.Select(b => b.Kategori).Distinct().OrderBy(k => k).Where(k => !Categories.Contains(k)))
            Categories.Add(k);

        OnPropertyChanged(nameof(AntalTitlar));
        OnPropertyChanged(nameof(AntalExemplar));
        Refresh();
    });

    /// <summary>Böcker som läggs i varukorgen härifrån skickas helst från den här butiken.</summary>
    protected override void OnAddedToCart(BookCard book)
    {
        if (Butik is not null) Shell.PreferredButikId = Butik.Id;
    }

    private bool Filter(object obj)
    {
        var b = (BookCard)obj;
        var s = SearchText.Trim();

        if (s.Length > 0 && !(b.Titel.Contains(s, StringComparison.OrdinalIgnoreCase)
                              || b.Forfattare.Contains(s, StringComparison.OrdinalIgnoreCase)
                              || b.Isbn.Contains(s, StringComparison.OrdinalIgnoreCase)))
            return false;
        if (SelectedCategory != AllCategories && b.Kategori != SelectedCategory) return false;
        if (OnlyInStock && !b.FinnsILager) return false;
        return true;
    }

    private void ClearFilters()
    {
        _searchText = string.Empty;
        _selectedCategory = AllCategories;
        _onlyInStock = false;
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(OnlyInStock));
        Refresh();
    }

    private void Refresh()
    {
        BooksView.Refresh();
        OnPropertyChanged(nameof(ResultCount));
    }

    private void ApplySort()
    {
        BooksView.SortDescriptions.Clear();
        BooksView.SortDescriptions.Add(SelectedSort switch
        {
            "Pris lägst först" => new SortDescription(nameof(BookCard.Pris), ListSortDirection.Ascending),
            "Pris högst först" => new SortDescription(nameof(BookCard.Pris), ListSortDirection.Descending),
            "Flest i lager" => new SortDescription(nameof(BookCard.ILager), ListSortDirection.Descending),
            _ => new SortDescription(nameof(BookCard.Titel), ListSortDirection.Ascending)
        });
    }
}
