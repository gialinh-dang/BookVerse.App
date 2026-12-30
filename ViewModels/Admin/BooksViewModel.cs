using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Data;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>En författare i bokformulärets checklista.</summary>
public class AuthorChoice : ObservableObject
{
    private bool _isSelected;

    public AuthorChoice(Forfattare author) => Author = author;

    public Forfattare Author { get; }
    public string Name => Author.FullName;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

/// <summary>Sidan "Sortiment": lista, skapa, redigera och ta bort titlar (VG).</summary>
public class BooksViewModel : PageViewModel
{
    private static readonly Regex IsbnRegex = new(@"^\d{13}$", RegexOptions.Compiled);

    private readonly BookService _books = new();
    private readonly AuthorService _authors = new();
    private readonly LookupService _lookup = new();

    private Bok? _selectedBook;
    private string _searchText = string.Empty;
    private string _authorSearch = string.Empty;
    private bool _isNew;
    private bool _isEditorOpen;

    // Formulärfält (strängar för tal, så att vi kan validera felaktig inmatning själva)
    private string _isbn = string.Empty;
    private string _titel = string.Empty;
    private string _sprak = "Svenska";
    private string _prisText = string.Empty;
    private DateTime? _utgivningsdatum;
    private string _antalSidorText = string.Empty;
    private string? _format;
    private Forlag? _selectedForlag;
    private Kategori? _selectedKategori;
    private string _beskrivning = string.Empty;

    public override string Title => "Sortiment";
    public override string Subtitle => "Alla titlar i BookVerse – lägg till, redigera och ta bort";

    public ObservableCollection<Bok> Books { get; } = new();
    public ICollectionView BooksView { get; }

    public ObservableCollection<Forlag> ForlagList { get; } = new();
    public ObservableCollection<Kategori> KategoriList { get; } = new();
    public ObservableCollection<AuthorChoice> AuthorChoices { get; } = new();
    public ICollectionView AuthorChoicesView { get; }
    public ObservableCollection<string> Errors { get; } = new();

    /// <summary>Standardformaten + de format som redan finns i databasen.</summary>
    public ObservableCollection<string> Formats { get; } = new(BookFormats.All);
    public IReadOnlyList<string> Languages => BookFormats.CommonLanguages;

    public Bok? SelectedBook
    {
        get => _selectedBook;
        set
        {
            if (SetProperty(ref _selectedBook, value) && value is not null)
                LoadIntoEditor(value);
        }
    }

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) BooksView.Refresh(); }
    }

    public string AuthorSearch
    {
        get => _authorSearch;
        set { if (SetProperty(ref _authorSearch, value)) AuthorChoicesView.Refresh(); }
    }

    public bool IsNew
    {
        get => _isNew;
        private set
        {
            if (SetProperty(ref _isNew, value)) OnPropertyChanged(nameof(EditorTitle));
        }
    }

    public bool IsEditorOpen
    {
        get => _isEditorOpen;
        private set => SetProperty(ref _isEditorOpen, value);
    }

    public string EditorTitle => IsNew ? "Ny titel" : "Redigera titel";

    public string Isbn { get => _isbn; set => SetProperty(ref _isbn, value); }
    public string Titel { get => _titel; set => SetProperty(ref _titel, value); }
    public string Sprak { get => _sprak; set => SetProperty(ref _sprak, value); }
    public string PrisText { get => _prisText; set => SetProperty(ref _prisText, value); }
    public DateTime? Utgivningsdatum { get => _utgivningsdatum; set => SetProperty(ref _utgivningsdatum, value); }
    public string AntalSidorText { get => _antalSidorText; set => SetProperty(ref _antalSidorText, value); }
    public string? Format { get => _format; set => SetProperty(ref _format, value); }
    public Forlag? SelectedForlag { get => _selectedForlag; set => SetProperty(ref _selectedForlag, value); }
    public Kategori? SelectedKategori { get => _selectedKategori; set => SetProperty(ref _selectedKategori, value); }
    public string Beskrivning { get => _beskrivning; set => SetProperty(ref _beskrivning, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RefreshCommand { get; }

    public BooksViewModel()
    {
        BooksView = CollectionViewSource.GetDefaultView(Books);
        BooksView.Filter = FilterBook;

        AuthorChoicesView = new CollectionViewSource { Source = AuthorChoices }.View;
        AuthorChoicesView.Filter = o => string.IsNullOrWhiteSpace(AuthorSearch)
                                        || ((AuthorChoice)o).Name.Contains(AuthorSearch.Trim(), StringComparison.OrdinalIgnoreCase);

        NewCommand = new RelayCommand(StartNew);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => IsEditorOpen);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => IsEditorOpen && !IsNew && SelectedBook is not null);
        CancelCommand = new RelayCommand(Cancel, () => IsEditorOpen);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var forlag = await _lookup.GetForlagAsync();
        var kategorier = await _lookup.GetKategorierAsync();
        var authors = await _authors.GetAllAsync();

        ForlagList.Clear();
        foreach (var f in forlag) ForlagList.Add(f);

        KategoriList.Clear();
        foreach (var k in kategorier) KategoriList.Add(k);

        AuthorChoices.Clear();
        foreach (var a in authors) AuthorChoices.Add(new AuthorChoice(a));

        await LoadBooksAsync(SelectedBook?.Isbn13);
    });

    private async Task LoadBooksAsync(string? selectIsbn)
    {
        var books = await _books.GetAllAsync();
        Books.Clear();
        foreach (var b in books) Books.Add(b);

        foreach (var f in Books.Select(b => b.Format).Distinct().Where(f => !Formats.Contains(f)))
            Formats.Add(f);

        var toSelect = Books.FirstOrDefault(b => b.Isbn13 == selectIsbn);
        if (toSelect is not null)
        {
            _selectedBook = null; // tvinga setter att köras och fylla formuläret med färsk data
            SelectedBook = toSelect;
        }
        else if (!IsNew)
        {
            CloseEditor();
        }
    }

    private void LoadIntoEditor(Bok b)
    {
        IsNew = false;
        Isbn = b.Isbn13;
        Titel = b.Titel;
        Sprak = b.Sprak;
        PrisText = b.Pris.ToString("0.00", CultureInfo.CurrentCulture);
        Utgivningsdatum = b.Utgivningsdatum.ToDateTime(TimeOnly.MinValue);
        AntalSidorText = b.AntalSidor?.ToString() ?? string.Empty;
        Format = b.Format;
        SelectedForlag = ForlagList.FirstOrDefault(f => f.Id == b.ForlagId);
        SelectedKategori = KategoriList.FirstOrDefault(k => k.Id == b.KategoriId);
        Beskrivning = b.Beskrivning ?? string.Empty;

        var selectedIds = b.Forfattare.Select(f => f.Id).ToHashSet();
        foreach (var c in AuthorChoices) c.IsSelected = selectedIds.Contains(c.Author.Id);

        AuthorSearch = string.Empty;
        Errors.Clear();
        IsEditorOpen = true;
    }

    private void StartNew()
    {
        _selectedBook = null;
        OnPropertyChanged(nameof(SelectedBook));

        IsNew = true;
        Isbn = string.Empty;
        Titel = string.Empty;
        Sprak = "Svenska";
        PrisText = string.Empty;
        Utgivningsdatum = DateTime.Today;
        AntalSidorText = string.Empty;
        Format = Formats.FirstOrDefault();
        SelectedForlag = null;
        SelectedKategori = null;
        Beskrivning = string.Empty;
        foreach (var c in AuthorChoices) c.IsSelected = false;

        AuthorSearch = string.Empty;
        Errors.Clear();
        IsEditorOpen = true;
    }

    private void Cancel()
    {
        if (!IsNew && SelectedBook is not null) LoadIntoEditor(SelectedBook);
        else CloseEditor();
    }

    private void CloseEditor()
    {
        IsNew = false;
        IsEditorOpen = false;
        Errors.Clear();
    }

    private async Task SaveAsync()
    {
        var input = await ValidateAsync();
        if (input is null) return; // felen visas i formuläret

        if (IsNew)
        {
            await _books.AddAsync(input);
            IsNew = false;
            ShowStatus($"\"{input.Titel}\" lades till i sortimentet.");
        }
        else
        {
            await _books.UpdateAsync(input);
            ShowStatus($"Ändringarna i \"{input.Titel}\" sparades.");
        }

        await RunBusyAsync(() => LoadBooksAsync(input.Isbn13));
    }

    private async Task DeleteAsync()
    {
        if (SelectedBook is null) return;
        var book = SelectedBook;

        var info = await _books.GetDeleteInfoAsync(book.Isbn13);
        if (info.AntalOrderrader > 0)
        {
            DialogService.ShowInfo(
                $"\"{book.Titel}\" förekommer i {info.AntalOrderrader} orderrad(er) och kan inte tas bort, " +
                "eftersom orderhistoriken måste finnas kvar.\n\nTips: ta bort boken från butikernas lager istället.",
                "Kan inte ta bort titeln");
            return;
        }

        var message = $"Vill du ta bort \"{book.Titel}\" ur sortimentet?";
        if (info.ExemplarILager > 0)
            message += $"\n\nBoken finns i lager i {info.AntalButiker} butik(er) ({info.ExemplarILager} st). " +
                       "Lagersaldot tas också bort.";
        message += "\n\nDetta kan inte ångras.";

        if (!DialogService.Confirm(message, "Ta bort titel")) return;

        await _books.DeleteAsync(book.Isbn13);
        Books.Remove(book);
        _selectedBook = null;
        OnPropertyChanged(nameof(SelectedBook));
        CloseEditor();
        ShowStatus($"\"{book.Titel}\" togs bort ur sortimentet.");
    }

    /// <summary>Validerar formuläret. Returnerar null om något är fel (felen läggs i Errors).</summary>
    private async Task<BookInput?> ValidateAsync()
    {
        Errors.Clear();
        var isbn = Isbn.Trim().Replace("-", "").Replace(" ", "");

        if (!IsbnRegex.IsMatch(isbn))
            Errors.Add("ISBN måste bestå av exakt 13 siffror.");
        else if (IsNew && await _books.ExistsAsync(isbn))
            Errors.Add($"Det finns redan en bok med ISBN {isbn}.");

        if (string.IsNullOrWhiteSpace(Titel)) Errors.Add("Titel måste anges.");
        else if (Titel.Trim().Length > 250) Errors.Add("Titeln får vara högst 250 tecken.");

        if (string.IsNullOrWhiteSpace(Sprak)) Errors.Add("Språk måste anges.");
        else if (Sprak.Trim().Length > 50) Errors.Add("Språk får vara högst 50 tecken.");

        decimal pris = 0;
        if (!TryParseDecimal(PrisText, out pris)) Errors.Add("Pris måste vara ett tal, t.ex. 199,00.");
        else if (pris < 0 || pris > 99_999_999m) Errors.Add("Pris måste vara 0 eller högre.");

        if (Utgivningsdatum is null) Errors.Add("Utgivningsdatum måste anges.");
        else if (Utgivningsdatum.Value.Year < 1450) Errors.Add("Utgivningsdatum verkar inte stämma.");

        int? antalSidor = null;
        if (!string.IsNullOrWhiteSpace(AntalSidorText))
        {
            if (int.TryParse(AntalSidorText.Trim(), out var sidor) && sidor > 0 && sidor <= 100_000)
                antalSidor = sidor;
            else
                Errors.Add("Antal sidor måste vara ett heltal större än 0.");
        }

        if (string.IsNullOrWhiteSpace(Format)) Errors.Add("Välj ett format.");
        if (SelectedForlag is null) Errors.Add("Välj ett förlag.");
        if (SelectedKategori is null) Errors.Add("Välj en kategori.");

        var authorIds = AuthorChoices.Where(c => c.IsSelected).Select(c => c.Author.Id).ToList();
        if (authorIds.Count == 0) Errors.Add("Välj minst en författare.");

        if (Beskrivning.Length > 2000) Errors.Add("Beskrivningen får vara högst 2000 tecken.");

        if (Errors.Count > 0) return null;

        return new BookInput(
            isbn, Titel, Sprak, pris,
            DateOnly.FromDateTime(Utgivningsdatum!.Value),
            antalSidor, Format!, SelectedForlag!.Id, SelectedKategori!.Id,
            Beskrivning, authorIds);
    }

    private static bool TryParseDecimal(string text, out decimal value) =>
        decimal.TryParse(text?.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out value)
        || decimal.TryParse(text?.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value);

    private bool FilterBook(object obj)
    {
        if (string.IsNullOrWhiteSpace(SearchText)) return true;
        var b = (Bok)obj;
        var s = SearchText.Trim();
        return b.Titel.Contains(s, StringComparison.OrdinalIgnoreCase)
               || b.Isbn13.Contains(s, StringComparison.OrdinalIgnoreCase)
               || b.ForfattareText.Contains(s, StringComparison.OrdinalIgnoreCase)
               || (b.Kategori?.Namn.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false);
    }
}
