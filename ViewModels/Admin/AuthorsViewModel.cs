using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>Sidan "Författare": lista, skapa, redigera och ta bort författare (VG).</summary>
public class AuthorsViewModel : PageViewModel
{
    private readonly AuthorService _service = new();

    private Forfattare? _selectedAuthor;
    private string _searchText = string.Empty;
    private bool _isNew;
    private bool _isEditorOpen;

    private string _fornamn = string.Empty;
    private string _efternamn = string.Empty;
    private DateTime? _fodelsedatum;
    private DateTime? _dodsdatum;

    public override string Title => "Författare";
    public override string Subtitle => "Hantera författarna bakom sortimentet";

    public ObservableCollection<Forfattare> Authors { get; } = new();
    public ICollectionView AuthorsView { get; }
    public ObservableCollection<string> Errors { get; } = new();

    public Forfattare? SelectedAuthor
    {
        get => _selectedAuthor;
        set
        {
            if (SetProperty(ref _selectedAuthor, value))
            {
                OnPropertyChanged(nameof(SelectedAuthorBooks));
                if (value is not null) LoadIntoEditor(value);
            }
        }
    }

    /// <summary>Titlarna som vald författare har skrivit (visas under formuläret).</summary>
    public IEnumerable<Bok> SelectedAuthorBooks =>
        SelectedAuthor?.Bocker.OrderBy(b => b.Titel) ?? Enumerable.Empty<Bok>();

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) AuthorsView.Refresh(); }
    }

    public bool IsNew
    {
        get => _isNew;
        private set { if (SetProperty(ref _isNew, value)) OnPropertyChanged(nameof(EditorTitle)); }
    }

    public bool IsEditorOpen
    {
        get => _isEditorOpen;
        private set => SetProperty(ref _isEditorOpen, value);
    }

    public string EditorTitle => IsNew ? "Ny författare" : "Redigera författare";

    public string Fornamn { get => _fornamn; set => SetProperty(ref _fornamn, value); }
    public string Efternamn { get => _efternamn; set => SetProperty(ref _efternamn, value); }
    public DateTime? Fodelsedatum { get => _fodelsedatum; set => SetProperty(ref _fodelsedatum, value); }
    public DateTime? Dodsdatum { get => _dodsdatum; set => SetProperty(ref _dodsdatum, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RefreshCommand { get; }

    public AuthorsViewModel()
    {
        AuthorsView = CollectionViewSource.GetDefaultView(Authors);
        AuthorsView.Filter = o => string.IsNullOrWhiteSpace(SearchText)
                                  || ((Forfattare)o).FullName.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase);

        NewCommand = new RelayCommand(StartNew);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => IsEditorOpen);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => IsEditorOpen && !IsNew && SelectedAuthor is not null);
        CancelCommand = new RelayCommand(Cancel, () => IsEditorOpen);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public override Task LoadAsync() => RunBusyAsync(() => LoadAuthorsAsync(SelectedAuthor?.Id));

    private async Task LoadAuthorsAsync(int? selectId)
    {
        var authors = await _service.GetAllAsync();
        Authors.Clear();
        foreach (var a in authors) Authors.Add(a);

        var toSelect = Authors.FirstOrDefault(a => a.Id == selectId);
        if (toSelect is not null)
        {
            _selectedAuthor = null;
            SelectedAuthor = toSelect;
        }
        else if (!IsNew)
        {
            CloseEditor();
        }
    }

    private void LoadIntoEditor(Forfattare a)
    {
        IsNew = false;
        Fornamn = a.Fornamn;
        Efternamn = a.Efternamn;
        Fodelsedatum = a.Fodelsedatum.ToDateTime(TimeOnly.MinValue);
        Dodsdatum = a.Dodsdatum?.ToDateTime(TimeOnly.MinValue);
        Errors.Clear();
        IsEditorOpen = true;
    }

    private void StartNew()
    {
        _selectedAuthor = null;
        OnPropertyChanged(nameof(SelectedAuthor));
        OnPropertyChanged(nameof(SelectedAuthorBooks));

        IsNew = true;
        Fornamn = string.Empty;
        Efternamn = string.Empty;
        Fodelsedatum = null;
        Dodsdatum = null;
        Errors.Clear();
        IsEditorOpen = true;
    }

    private void Cancel()
    {
        if (!IsNew && SelectedAuthor is not null) LoadIntoEditor(SelectedAuthor);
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
        var input = Validate();
        if (input is null) return;

        int id;
        if (IsNew)
        {
            id = await _service.AddAsync(input);
            IsNew = false;
            ShowStatus($"{input.Fornamn} {input.Efternamn} lades till.");
        }
        else
        {
            await _service.UpdateAsync(input);
            id = input.Id;
            ShowStatus($"Ändringarna för {input.Fornamn} {input.Efternamn} sparades.");
        }

        await RunBusyAsync(() => LoadAuthorsAsync(id));
    }

    private async Task DeleteAsync()
    {
        if (SelectedAuthor is null) return;
        var author = SelectedAuthor;

        var message = $"Vill du ta bort {author.FullName}?";
        if (author.AntalTitlar > 0)
            message += $"\n\nFörfattaren är kopplad till {author.AntalTitlar} titel/titlar: {author.TitlarText}.\n" +
                       "Kopplingarna tas bort, men böckerna finns kvar i sortimentet.";
        message += "\n\nDetta kan inte ångras.";

        if (!DialogService.Confirm(message, "Ta bort författare")) return;

        await _service.DeleteAsync(author.Id);
        Authors.Remove(author);
        _selectedAuthor = null;
        OnPropertyChanged(nameof(SelectedAuthor));
        OnPropertyChanged(nameof(SelectedAuthorBooks));
        CloseEditor();
        ShowStatus($"{author.FullName} togs bort.");
    }

    private AuthorInput? Validate()
    {
        Errors.Clear();

        if (string.IsNullOrWhiteSpace(Fornamn)) Errors.Add("Förnamn måste anges.");
        else if (Fornamn.Trim().Length > 100) Errors.Add("Förnamn får vara högst 100 tecken.");

        if (string.IsNullOrWhiteSpace(Efternamn)) Errors.Add("Efternamn måste anges.");
        else if (Efternamn.Trim().Length > 100) Errors.Add("Efternamn får vara högst 100 tecken.");

        if (Fodelsedatum is null) Errors.Add("Födelsedatum måste anges.");
        else if (Fodelsedatum.Value.Date >= DateTime.Today) Errors.Add("Födelsedatum måste ligga i det förflutna.");

        if (Dodsdatum is not null)
        {
            if (Fodelsedatum is not null && Dodsdatum.Value.Date <= Fodelsedatum.Value.Date)
                Errors.Add("Dödsdatum måste vara efter födelsedatum.");
            if (Dodsdatum.Value.Date > DateTime.Today)
                Errors.Add("Dödsdatum kan inte ligga i framtiden.");
        }

        if (Errors.Count > 0) return null;

        return new AuthorInput(
            IsNew ? 0 : SelectedAuthor!.Id,
            Fornamn, Efternamn,
            DateOnly.FromDateTime(Fodelsedatum!.Value),
            Dodsdatum is null ? null : DateOnly.FromDateTime(Dodsdatum.Value));
    }
}
