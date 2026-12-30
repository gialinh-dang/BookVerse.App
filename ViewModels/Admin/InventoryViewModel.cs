using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>Sidan "Lagersaldo": visa, lägg till, ändra och ta bort böcker i en butik.</summary>
public class InventoryViewModel : PageViewModel
{
    private readonly InventoryService _inventory = new();
    private readonly LookupService _lookup = new();

    private Butik? _selectedButik;
    private InventoryRow? _selectedRow;
    private BookOption? _bookToAdd;
    private string _quantityToAdd = "1";
    private string _searchText = string.Empty;
    private Butik? _transferTarget;
    private string _transferQuantity = "1";

    public override string Title => "Lagersaldo";
    public override string Subtitle => "Se och hantera lagret i varje butik";

    public ObservableCollection<Butik> Butiker { get; } = new();
    public ObservableCollection<InventoryRow> Rows { get; } = new();
    public ObservableCollection<BookOption> AllBooks { get; } = new();

    /// <summary>Filtrerad vy av Rows (sökrutan).</summary>
    public ICollectionView RowsView { get; }

    public Butik? SelectedButik
    {
        get => _selectedButik;
        set
        {
            if (SetProperty(ref _selectedButik, value))
            {
                OnPropertyChanged(nameof(OtherStores));
                TransferTarget = OtherStores.FirstOrDefault();
                _ = LoadInventoryAsync(); // ladda butikens lager asynkront
            }
        }
    }

    public InventoryRow? SelectedRow
    {
        get => _selectedRow;
        set => SetProperty(ref _selectedRow, value);
    }

    /// <summary>Butiker man kan flytta till (alla utom den valda).</summary>
    public IEnumerable<Butik> OtherStores => Butiker.Where(b => b.Id != SelectedButik?.Id);

    public Butik? TransferTarget
    {
        get => _transferTarget;
        set => SetProperty(ref _transferTarget, value);
    }

    public string TransferQuantity
    {
        get => _transferQuantity;
        set => SetProperty(ref _transferQuantity, value);
    }

    public BookOption? BookToAdd
    {
        get => _bookToAdd;
        set
        {
            if (SetProperty(ref _bookToAdd, value)) OnPropertyChanged(nameof(BookToAddInfo));
        }
    }

    /// <summary>Visar om vald bok redan finns i butiken.</summary>
    public string BookToAddInfo
    {
        get
        {
            if (BookToAdd is null) return string.Empty;
            var existing = Rows.FirstOrDefault(r => r.Isbn == BookToAdd.Isbn);
            return existing is null
                ? "Boken finns inte i butiken ännu – en ny lagerrad skapas."
                : $"Finns redan i butiken ({existing.Antal} st) – antalet ökas.";
        }
    }

    public string QuantityToAdd
    {
        get => _quantityToAdd;
        set => SetProperty(ref _quantityToAdd, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value)) RowsView.Refresh();
        }
    }

    public int TotalTitlar => Rows.Count;
    public int TotalExemplar => Rows.Sum(r => r.Antal);
    public decimal TotalVarde => Rows.Sum(r => r.Lagervarde);

    public ICommand RefreshCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand TransferCommand { get; }

    public InventoryViewModel()
    {
        RowsView = CollectionViewSource.GetDefaultView(Rows);
        RowsView.Filter = FilterRow;

        RefreshCommand = new AsyncRelayCommand(LoadInventoryAsync, () => SelectedButik is not null);
        AddCommand = new AsyncRelayCommand(AddAsync, () => SelectedButik is not null && BookToAdd is not null);
        IncreaseCommand = new AsyncRelayCommand(p => ChangeQuantityAsync(p as InventoryRow, +1), p => p is InventoryRow);
        DecreaseCommand = new AsyncRelayCommand(p => ChangeQuantityAsync(p as InventoryRow, -1),
            p => p is InventoryRow { Antal: > 0 });
        RemoveCommand = new AsyncRelayCommand(p => RemoveAsync(p as InventoryRow), p => p is InventoryRow);
        TransferCommand = new AsyncRelayCommand(TransferAsync,
            () => SelectedRow is { Antal: > 0 } && SelectedButik is not null && TransferTarget is not null);
    }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var previousId = SelectedButik?.Id;

        var butiker = await _lookup.GetButikerAsync();
        var books = await _lookup.GetBookOptionsAsync();

        Butiker.Clear();
        foreach (var b in butiker) Butiker.Add(b);

        AllBooks.Clear();
        foreach (var b in books) AllBooks.Add(b);

        // Behåll vald butik (eller välj första) – setter:n laddar lagret.
        _selectedButik = null;
        SelectedButik = Butiker.FirstOrDefault(b => b.Id == previousId) ?? Butiker.FirstOrDefault();
    });

    private async Task LoadInventoryAsync()
    {
        if (SelectedButik is null) return;
        var butikId = SelectedButik.Id;

        await RunBusyAsync(async () =>
        {
            var rows = await _inventory.GetInventoryAsync(butikId);
            if (SelectedButik?.Id != butikId) return; // användaren hann byta butik under laddningen
            Rows.Clear();
            foreach (var r in rows) Rows.Add(r);
            RaiseTotals();
        });
    }

    private async Task AddAsync()
    {
        if (SelectedButik is null || BookToAdd is null) return;

        if (!int.TryParse(QuantityToAdd, out var antal) || antal <= 0 || antal > 10000)
        {
            DialogService.ShowInfo("Ange ett antal mellan 1 och 10 000.", "Ogiltigt antal");
            return;
        }

        var book = BookToAdd;
        var newTotal = await _inventory.AddToStoreAsync(SelectedButik.Id, book.Isbn, antal);
        await LoadInventoryAsync();

        SelectedRow = Rows.FirstOrDefault(r => r.Isbn == book.Isbn);
        BookToAdd = null;
        QuantityToAdd = "1";
        ShowStatus($"{antal} st \"{book.Titel}\" lades till i {SelectedButik.Butiksnamn}. Nytt saldo: {newTotal}.");
    }

    private async Task ChangeQuantityAsync(InventoryRow? row, int delta)
    {
        if (row is null || SelectedButik is null) return;
        var newAntal = row.Antal + delta;
        if (newAntal < 0) return;

        await _inventory.SetQuantityAsync(SelectedButik.Id, row.Isbn, newAntal);
        row.Antal = newAntal; // uppdatera raden direkt utan att ladda om hela listan
        RaiseTotals();
        ShowStatus($"\"{row.Titel}\": nytt saldo {newAntal} st.");
    }

    private async Task RemoveAsync(InventoryRow? row)
    {
        if (row is null || SelectedButik is null) return;

        if (!DialogService.Confirm(
                $"Ta bort \"{row.Titel}\" från {SelectedButik.Butiksnamn}?\n\n" +
                $"Butiken har {row.Antal} st i lager. Boken finns kvar i sortimentet.",
                "Ta bort från butik"))
            return;

        await _inventory.RemoveFromStoreAsync(SelectedButik.Id, row.Isbn);
        Rows.Remove(row);
        RaiseTotals();
        ShowStatus($"\"{row.Titel}\" togs bort från {SelectedButik.Butiksnamn}.");
    }

    /// <summary>Flyttar exemplar till en annan butik via den lagrade proceduren FlyttaBok.</summary>
    private async Task TransferAsync()
    {
        if (SelectedRow is null || SelectedButik is null || TransferTarget is null) return;
        var row = SelectedRow;

        if (!int.TryParse(TransferQuantity, out var antal) || antal <= 0 || antal > row.Antal)
        {
            DialogService.ShowInfo($"Ange ett antal mellan 1 och {row.Antal}.", "Ogiltigt antal");
            return;
        }

        if (!DialogService.Confirm(
                $"Flytta {antal} st \"{row.Titel}\" från {SelectedButik.Butiksnamn} till {TransferTarget.Butiksnamn}?",
                "Flytta böcker"))
            return;

        await _inventory.TransferAsync(SelectedButik.Id, TransferTarget.Id, row.Isbn, antal);
        var target = TransferTarget.Butiksnamn;
        await LoadInventoryAsync();
        SelectedRow = Rows.FirstOrDefault(r => r.Isbn == row.Isbn);
        TransferQuantity = "1";
        ShowStatus($"{antal} st \"{row.Titel}\" flyttades till {target} (proceduren FlyttaBok).");
    }

    private bool FilterRow(object obj)
    {
        if (string.IsNullOrWhiteSpace(SearchText)) return true;
        var r = (InventoryRow)obj;
        var s = SearchText.Trim();
        return r.Titel.Contains(s, StringComparison.OrdinalIgnoreCase)
               || r.Forfattare.Contains(s, StringComparison.OrdinalIgnoreCase)
               || r.Isbn.Contains(s, StringComparison.OrdinalIgnoreCase);
    }

    private void RaiseTotals()
    {
        OnPropertyChanged(nameof(TotalTitlar));
        OnPropertyChanged(nameof(TotalExemplar));
        OnPropertyChanged(nameof(TotalVarde));
        OnPropertyChanged(nameof(BookToAddInfo));
    }
}
