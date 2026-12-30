using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>2. Boksamling: sök på titel, författare och ISBN och filtrera på språk, kategori och pris.</summary>
public class CollectionViewModel : StorePageViewModel
{
    public const string AllLanguages = "Alla språk";
    public const string AllCategories = "Alla kategorier";

    private readonly CatalogService _catalog = new();
    private string _searchText = string.Empty;
    private string _selectedLanguage = AllLanguages;
    private string _selectedCategory = AllCategories;
    private string _minPrisText = string.Empty;
    private string _maxPrisText = string.Empty;
    private bool _onlyInStock;
    private string _selectedSort = "Titel A–Ö";

    public override string Title => "Boksamling";
    public override string Subtitle => "Hela sortimentet";

    public ObservableCollection<BookCard> Books { get; } = new();
    public ICollectionView BooksView { get; }
    public ObservableCollection<string> Languages { get; } = new() { AllLanguages };
    public ObservableCollection<string> Categories { get; } = new() { AllCategories };
    public IReadOnlyList<string> SortOptions { get; } = new[] { "Titel A–Ö", "Pris lägst först", "Pris högst först", "Nyast först" };

    public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) Refresh(); } }
    public string SelectedLanguage { get => _selectedLanguage; set { if (SetProperty(ref _selectedLanguage, value ?? AllLanguages)) Refresh(); } }
    public string SelectedCategory { get => _selectedCategory; set { if (SetProperty(ref _selectedCategory, value ?? AllCategories)) Refresh(); } }
    public string MinPrisText { get => _minPrisText; set { if (SetProperty(ref _minPrisText, value)) Refresh(); } }
    public string MaxPrisText { get => _maxPrisText; set { if (SetProperty(ref _maxPrisText, value)) Refresh(); } }
    public bool OnlyInStock { get => _onlyInStock; set { if (SetProperty(ref _onlyInStock, value)) Refresh(); } }
    public string SelectedSort { get => _selectedSort; set { if (SetProperty(ref _selectedSort, value)) ApplySort(); } }

    public int ResultCount => BooksView.Cast<object>().Count();

    public ICommand ClearFiltersCommand { get; }

    public CollectionViewModel(CustomerShellViewModel shell) : base(shell)
    {
        BooksView = CollectionViewSource.GetDefaultView(Books);
        BooksView.Filter = Filter;
        ApplySort();
        ClearFiltersCommand = new RelayCommand(() => PresetFilter(null, null));
    }

    /// <summary>Anropas från startsidans kategorier och författare och från sökrutan i toppmenyn.</summary>
    public void PresetFilter(string? search, string? kategori)
    {
        _searchText = search ?? string.Empty;
        _selectedCategory = kategori ?? AllCategories;
        _selectedLanguage = AllLanguages;
        _minPrisText = _maxPrisText = string.Empty;
        _onlyInStock = false;
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(SelectedLanguage));
        OnPropertyChanged(nameof(MinPrisText));
        OnPropertyChanged(nameof(MaxPrisText));
        OnPropertyChanged(nameof(OnlyInStock));
        Refresh();
    }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var cards = await _catalog.GetAllCardsAsync();
        Books.Clear();
        foreach (var c in cards) Books.Add(c);

        // Listorna fylls bara på (aldrig Clear) så att ComboBoxarnas val inte nollställs.
        foreach (var l in cards.Select(c => c.Sprak).Distinct().OrderBy(s => s).Where(s => !Languages.Contains(s)))
            Languages.Add(l);
        foreach (var k in cards.Select(c => c.Kategori).Distinct().OrderBy(s => s).Where(s => !Categories.Contains(s)))
            Categories.Add(k);

        Refresh();
    });

    private bool Filter(object obj)
    {
        var b = (BookCard)obj;
        var s = SearchText.Trim();

        if (s.Length > 0 && !(b.Titel.Contains(s, StringComparison.OrdinalIgnoreCase)
                              || b.Forfattare.Contains(s, StringComparison.OrdinalIgnoreCase)
                              || b.Isbn.Contains(s, StringComparison.OrdinalIgnoreCase)))
            return false;
        if (SelectedLanguage != AllLanguages && b.Sprak != SelectedLanguage) return false;
        if (SelectedCategory != AllCategories && b.Kategori != SelectedCategory) return false;
        if (TryParse(MinPrisText, out var min) && b.Pris < min) return false;
        if (TryParse(MaxPrisText, out var max) && b.Pris > max) return false;
        if (OnlyInStock && !b.FinnsILager) return false;
        return true;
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
            "Nyast först" => new SortDescription(nameof(BookCard.Utgiven), ListSortDirection.Descending),
            _ => new SortDescription(nameof(BookCard.Titel), ListSortDirection.Ascending)
        });
    }

    private static bool TryParse(string text, out decimal value) =>
        decimal.TryParse(text?.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out value);
}
