using System.Collections.ObjectModel;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>1. Startsida: utvalda böcker, kategorier, författare och om BookVerse.</summary>
public class HomeViewModel : StorePageViewModel
{
    private readonly CatalogService _catalog = new();
    private readonly LookupService _lookup = new();
    private int _totalTitlar;

    public override string Title => "Startsida";
    public override string Subtitle => "Välkommen till BookVerse";

    public ObservableCollection<BookCard> Featured { get; } = new();
    public ObservableCollection<CategoryCard> Categories { get; } = new();
    public ObservableCollection<AuthorCard> Authors { get; } = new();
    public ObservableCollection<Butik> Butiker { get; } = new();

    public int TotalTitlar { get => _totalTitlar; private set => SetProperty(ref _totalTitlar, value); }

    public ICommand BrowseCommand { get; }
    public ICommand OpenCategoryCommand { get; }
    public ICommand OpenAuthorCommand { get; }

    public HomeViewModel(CustomerShellViewModel shell) : base(shell)
    {
        BrowseCommand = new RelayCommand(() => Shell.ShowCollection(null, null));
        OpenCategoryCommand = new RelayCommand(p => { if (p is CategoryCard c) Shell.ShowCollection(null, c.Namn); });
        OpenAuthorCommand = new RelayCommand(p => { if (p is AuthorCard a) Shell.ShowCollection(a.Namn, null); });
    }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var cards = await _catalog.GetAllCardsAsync();
        var categories = await _catalog.GetCategoriesAsync();
        var authors = await _catalog.GetTopAuthorsAsync(10);
        var butiker = await _lookup.GetButikerAsync();

        TotalTitlar = cards.Count;
        Fill(Featured, cards.Where(c => c.FinnsILager).OrderByDescending(c => c.Utgiven).Take(10));
        Fill(Categories, categories);
        Fill(Authors, authors);
        Fill(Butiker, butiker);
    });

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var i in items) target.Add(i);
    }
}
