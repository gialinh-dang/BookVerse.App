using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.RegularExpressions;
using System.Windows.Data;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>5. Kunder: lista, sök, lägg till, redigera och ta bort kunder.</summary>
public class CustomersViewModel : PageViewModel
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    private readonly CustomerService _service = new();

    private CustomerRow? _selectedRow;
    private string _searchText = string.Empty;
    private bool _isNew;
    private bool _isEditorOpen;
    private string _fornamn = string.Empty, _efternamn = string.Empty, _epost = string.Empty, _telefon = string.Empty;

    public override string Title => "Kunder";
    public override string Subtitle => "Kundregister med köphistorik";

    public ObservableCollection<CustomerRow> Rows { get; } = new();
    public ICollectionView RowsView { get; }
    public ObservableCollection<string> Errors { get; } = new();

    public CustomerRow? SelectedRow
    {
        get => _selectedRow;
        set
        {
            if (!SetProperty(ref _selectedRow, value) || value is null) return;
            IsNew = false;
            Fornamn = value.Kund.Fornamn;
            Efternamn = value.Kund.Efternamn;
            Epost = value.Kund.Epost;
            Telefon = value.Kund.Telefon ?? string.Empty;
            Errors.Clear();
            IsEditorOpen = true;
        }
    }

    public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) RowsView.Refresh(); } }

    public bool IsNew
    {
        get => _isNew;
        private set { if (SetProperty(ref _isNew, value)) OnPropertyChanged(nameof(EditorTitle)); }
    }

    public bool IsEditorOpen { get => _isEditorOpen; private set => SetProperty(ref _isEditorOpen, value); }
    public string EditorTitle => IsNew ? "Ny kund" : "Redigera kund";

    public string Fornamn { get => _fornamn; set => SetProperty(ref _fornamn, value); }
    public string Efternamn { get => _efternamn; set => SetProperty(ref _efternamn, value); }
    public string Epost { get => _epost; set => SetProperty(ref _epost, value); }
    public string Telefon { get => _telefon; set => SetProperty(ref _telefon, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand RefreshCommand { get; }

    public CustomersViewModel()
    {
        RowsView = CollectionViewSource.GetDefaultView(Rows);
        RowsView.Filter = o =>
        {
            var r = (CustomerRow)o;
            var s = SearchText.Trim();
            return s.Length == 0
                   || r.Kund.FullName.Contains(s, StringComparison.OrdinalIgnoreCase)
                   || r.Kund.Epost.Contains(s, StringComparison.OrdinalIgnoreCase);
        };

        NewCommand = new RelayCommand(StartNew);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => IsEditorOpen);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => IsEditorOpen && !IsNew && SelectedRow is not null);
        CancelCommand = new RelayCommand(Cancel, () => IsEditorOpen);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public override Task LoadAsync() => RunBusyAsync(() => LoadRowsAsync(SelectedRow?.Kund.Id));

    private async Task LoadRowsAsync(int? selectId)
    {
        var rows = await _service.GetAllAsync();
        Rows.Clear();
        foreach (var r in rows) Rows.Add(r);

        var toSelect = Rows.FirstOrDefault(r => r.Kund.Id == selectId);
        _selectedRow = null;
        if (toSelect is not null) SelectedRow = toSelect;
        else
        {
            OnPropertyChanged(nameof(SelectedRow));
            if (!IsNew) IsEditorOpen = false;
        }
    }

    private void StartNew()
    {
        _selectedRow = null;
        OnPropertyChanged(nameof(SelectedRow));
        IsNew = true;
        Fornamn = Efternamn = Epost = Telefon = string.Empty;
        Errors.Clear();
        IsEditorOpen = true;
    }

    private void Cancel()
    {
        if (!IsNew && SelectedRow is not null)
        {
            var row = SelectedRow;
            _selectedRow = null;
            SelectedRow = row; // läs in de sparade värdena igen
        }
        else
        {
            IsNew = false;
            IsEditorOpen = false;
            Errors.Clear();
        }
    }

    private async Task SaveAsync()
    {
        Errors.Clear();
        if (string.IsNullOrWhiteSpace(Fornamn)) Errors.Add("Förnamn måste anges.");
        else if (Fornamn.Trim().Length > 100) Errors.Add("Förnamn får vara högst 100 tecken.");
        if (string.IsNullOrWhiteSpace(Efternamn)) Errors.Add("Efternamn måste anges.");
        else if (Efternamn.Trim().Length > 100) Errors.Add("Efternamn får vara högst 100 tecken.");
        if (!EmailRegex.IsMatch(Epost.Trim())) Errors.Add("Ange en giltig e-postadress.");
        if (Telefon.Trim().Length > 25) Errors.Add("Telefon får vara högst 25 tecken.");
        if (Errors.Count > 0) return;

        Kund kund;
        if (IsNew)
        {
            kund = await _service.RegisterAsync(new CustomerInput(0, Fornamn, Efternamn, Epost, Telefon));
            IsNew = false;
            ShowStatus($"{kund.FullName} lades till.");
        }
        else
        {
            kund = await _service.UpdateAsync(new CustomerInput(SelectedRow!.Kund.Id, Fornamn, Efternamn, Epost, Telefon));
            ShowStatus($"Ändringarna för {kund.FullName} sparades.");
        }

        await RunBusyAsync(() => LoadRowsAsync(kund.Id));
    }

    private async Task DeleteAsync()
    {
        if (SelectedRow is null) return;
        var row = SelectedRow;

        if (row.AntalOrdrar > 0)
        {
            DialogService.ShowInfo(
                $"{row.Kund.FullName} har {row.AntalOrdrar} order(s) och kan inte tas bort, eftersom orderhistoriken måste sparas.",
                "Kan inte ta bort kunden");
            return;
        }

        if (!DialogService.Confirm($"Vill du ta bort {row.Kund.FullName}?\n\nDetta kan inte ångras.", "Ta bort kund")) return;

        await _service.DeleteAsync(row.Kund.Id);
        Rows.Remove(row);
        _selectedRow = null;
        OnPropertyChanged(nameof(SelectedRow));
        IsEditorOpen = false;
        ShowStatus($"{row.Kund.FullName} togs bort.");
    }
}
