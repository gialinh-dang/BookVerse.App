using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>Ett butiksval i kassan, med information om butiken kan leverera hela varukorgen.</summary>
public record StoreChoice(Butik Butik, bool KanLeverera)
{
    public string Display => KanLeverera ? $"{Butik.Butiksnamn}  ✓ allt i lager" : $"{Butik.Butiksnamn}  (saknar böcker)";
}

/// <summary>4. Varukorg: antal, totalsumma, betalning och leverans. Beställningen sparas i databasen.</summary>
public class CartViewModel : StorePageViewModel
{
    private static readonly Regex PostnummerRegex = new(@"^\d{5}$");

    private readonly LookupService _lookup = new();
    private readonly OrderService _orders = new();

    private StoreChoice? _selectedStore;
    private string _adress = string.Empty;
    private string _postnummer = string.Empty;
    private string _stad = string.Empty;
    private string _transportor = DbValues.Transportorer[0];
    private string _betalningsmetod = DbValues.OnlineBetalningsmetoder[0];

    public override string Title => "Varukorg";
    public override string Subtitle => "Din beställning";

    public ObservableCollection<StoreChoice> Stores { get; } = new();
    public ObservableCollection<string> Errors { get; } = new();
    public IReadOnlyList<string> Transportorer => DbValues.Transportorer;
    public IReadOnlyList<string> Betalningsmetoder => DbValues.OnlineBetalningsmetoder;

    public StoreChoice? SelectedStore { get => _selectedStore; set => SetProperty(ref _selectedStore, value); }
    public string Adress { get => _adress; set => SetProperty(ref _adress, value); }
    public string Postnummer { get => _postnummer; set => SetProperty(ref _postnummer, value); }
    public string Stad { get => _stad; set => SetProperty(ref _stad, value); }
    public string Transportor { get => _transportor; set => SetProperty(ref _transportor, value); }
    public string Betalningsmetod { get => _betalningsmetod; set => SetProperty(ref _betalningsmetod, value); }

    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand CheckoutCommand { get; }
    public ICommand GoToAccountCommand { get; }
    public ICommand ContinueShoppingCommand { get; }

    public CartViewModel(CustomerShellViewModel shell) : base(shell)
    {
        IncreaseCommand = new AsyncRelayCommand(p => ChangeAsync(p as CartItem, +1));
        DecreaseCommand = new AsyncRelayCommand(p => ChangeAsync(p as CartItem, -1));
        RemoveCommand = new AsyncRelayCommand(p => RemoveAsync(p as CartItem));
        CheckoutCommand = new AsyncRelayCommand(CheckoutAsync, () => !Shell.Cart.IsEmpty);
        GoToAccountCommand = new RelayCommand(() => Shell.Navigate("Account"));
        ContinueShoppingCommand = new RelayCommand(() => Shell.Navigate("Collection"));
    }

    public override Task LoadAsync() => RunBusyAsync(RefreshStoresAsync);

    /// <summary>Kontrollerar i databasen vilka butiker som har hela varukorgen i lager.</summary>
    private async Task RefreshStoresAsync()
    {
        var butiker = await _lookup.GetButikerAsync();
        var lines = Shell.Cart.Items.Select(i => new CheckoutLine(i.Isbn, i.Antal)).ToList();
        var kan = lines.Count == 0 ? new List<int>() : await _orders.GetStoresThatCanDeliverAsync(lines);

        // Förval: tidigare val, annars butiken från stadssidan där boken lades i varukorgen (punkt 02).
        var previousId = SelectedStore?.Butik.Id ?? Shell.PreferredButikId;
        Stores.Clear();
        foreach (var b in butiker.OrderByDescending(b => kan.Contains(b.Id)).ThenBy(b => b.Butiksnamn))
            Stores.Add(new StoreChoice(b, kan.Contains(b.Id)));

        SelectedStore = Stores.FirstOrDefault(s => s.Butik.Id == previousId && s.KanLeverera)
                        ?? Stores.FirstOrDefault(s => s.KanLeverera)
                        ?? Stores.FirstOrDefault();
    }

    private async Task ChangeAsync(CartItem? item, int delta)
    {
        if (item is null) return;
        Shell.Cart.SetQuantity(item, item.Antal + delta);
        await RefreshStoresAsync();
    }

    private async Task RemoveAsync(CartItem? item)
    {
        if (item is null) return;
        Shell.Cart.Remove(item);
        await RefreshStoresAsync();
    }

    private async Task CheckoutAsync()
    {
        Errors.Clear();
        var postnr = Postnummer.Replace(" ", "");

        if (Shell.CurrentCustomer is null) Errors.Add("Logga in eller skapa ett konto för att beställa.");
        if (SelectedStore is null) Errors.Add("Välj vilken butik ordern ska skickas från.");
        else if (!SelectedStore.KanLeverera) Errors.Add("Den valda butiken har inte alla böcker i lager – välj en annan butik.");
        if (string.IsNullOrWhiteSpace(Adress)) Errors.Add("Ange leveransadress.");
        else if (Adress.Trim().Length > 200) Errors.Add("Adressen får vara högst 200 tecken.");
        if (!PostnummerRegex.IsMatch(postnr)) Errors.Add("Postnummer måste vara 5 siffror.");
        if (string.IsNullOrWhiteSpace(Stad)) Errors.Add("Ange stad.");
        if (Errors.Count > 0)
        {
            // Punkt 08: felen visas direkt ovanför knappen och sammanfattas i statusraden.
            ShowStatus($"Beställningen kunde inte skickas – {Errors.Count} uppgift(er) saknas eller är fel.");
            return;
        }

        var input = new CheckoutInput(
            Shell.CurrentCustomer!.Id, SelectedStore!.Butik.Id,
            Shell.Cart.Items.Select(i => new CheckoutLine(i.Isbn, i.Antal)).ToList(),
            Betalningsmetod, Transportor, Adress, postnr, Stad);

        var total = Shell.Cart.Total;
        var orderId = 0;
        await RunBusyAsync(async () => orderId = await _orders.PlaceOrderAsync(input));
        if (orderId == 0) return; // fel visades redan

        Shell.Cart.Clear();
        Adress = Postnummer = Stad = string.Empty;
        DialogService.ShowInfo(
            $"Tack för din beställning!\n\nOrdernummer: {orderId}\nBelopp: {total:N2} kr\nBetalning: {Betalningsmetod}\n\n" +
            "Du kan följa ordern under Mitt konto.", "Beställningen är mottagen");
        Shell.Navigate("Account");
    }
}
