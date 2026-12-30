using System.Collections.ObjectModel;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>
/// 3. Bokdetaljer: omslag, sammanfattning (punkt 07), förlag, sidor, författare och lagerstatus per butik.
/// Tillbaka-knappen finns i skalet (punkt 11) och går till föregående sida.
/// </summary>
public class BookDetailsViewModel : StorePageViewModel
{
    private readonly CatalogService _catalog = new();
    private Bok? _book;
    private string _quantityText = "1";

    public override string Title => Book?.Titel ?? "Bok";
    public override string Subtitle => "Bokdetaljer";

    public string Isbn { get; set; } = string.Empty;

    public Bok? Book
    {
        get => _book;
        private set
        {
            if (!SetProperty(ref _book, value)) return;
            OnPropertyChanged(nameof(ForfattareText));
            OnPropertyChanged(nameof(TotalILager));
            OnPropertyChanged(nameof(LagerText));
            OnPropertyChanged(nameof(FinnsILager));
            OnPropertyChanged(nameof(Omslag));
            OnPropertyChanged(nameof(Ornament));
            OnPropertyChanged(nameof(Cover));
            OnPropertyChanged(nameof(Sammanfattning));
            OnPropertyChanged(nameof(LagerBrush));
        }
    }

    public ObservableCollection<StoreStock> Stock { get; } = new();

    public string ForfattareText => Book?.ForfattareText ?? string.Empty;
    public int TotalILager => Book?.TotaltILager ?? 0;
    public bool FinnsILager => TotalILager > 0;
    public string LagerText => TotalILager switch
    {
        0 => "Slut i lager",
        <= 3 => $"Få kvar – {TotalILager} st",
        _ => $"I lager – {TotalILager} st totalt"
    };
    public string Omslag => CoverPalette.For(Isbn);
    public string Ornament => CoverPalette.OrnamentFor(Isbn);

    /// <summary>Riktigt omslag (punkt 06), annars null → reservomslaget syns.</summary>
    public string? Cover => string.IsNullOrWhiteSpace(Book?.CoverImageUrl) ? null : Book!.CoverImageUrl;

    /// <summary>Punkt 07: sammanfattningen kommer från kolumnen Böcker.Beskrivning.</summary>
    public string Sammanfattning => string.IsNullOrWhiteSpace(Book?.Beskrivning)
        ? "Det finns ingen sammanfattning för den här boken ännu."
        : Book!.Beskrivning!;

    /// <summary>Grön = i lager, guld = få kvar, röd = slut.</summary>
    public string LagerBrush => TotalILager switch { 0 => "#9E3B2F", <= 3 => "#B07A1E", _ => "#3E6B4C" };

    public string QuantityText { get => _quantityText; set => SetProperty(ref _quantityText, value); }

    public ICommand AddThisToCartCommand { get; }

    public BookDetailsViewModel(CustomerShellViewModel shell) : base(shell)
    {
        AddThisToCartCommand = new RelayCommand(AddThisToCart, () => FinnsILager);
    }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var bok = await _catalog.GetDetailsAsync(Isbn);
        Book = bok;
        QuantityText = "1";
        Stock.Clear();
        if (bok is null) return;
        foreach (var l in bok.LagerSaldon.OrderBy(l => l.Butik!.Butiksnamn))
            Stock.Add(new StoreStock(l.ButikId, l.Butik!.Butiksnamn, l.Butik.Stad, l.Antal));
        OnPropertyChanged(nameof(Title));
    });

    private void AddThisToCart()
    {
        if (Book is null) return;
        if (!int.TryParse(QuantityText, out var antal) || antal <= 0)
        {
            DialogService.ShowInfo("Ange ett antal större än 0.", "Ogiltigt antal");
            return;
        }

        var inCart = Shell.Cart.QuantityOf(Book.Isbn13);
        if (inCart + antal > TotalILager)
        {
            DialogService.ShowInfo($"Det finns {TotalILager} st i lager och du har redan {inCart} st i varukorgen.",
                                   "Inte tillräckligt i lager");
            return;
        }

        Shell.Cart.Add(Book.Isbn13, Book.Titel, Book.ForfattareText, Book.Pris, antal);
        ShowStatus($"{antal} st \"{Book.Titel}\" lades i varukorgen.");
    }
}
