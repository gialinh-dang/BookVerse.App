using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>5. Mitt konto: inloggning med e-post, kunduppgifter, köphistorik, betalstatus och orderspårning.</summary>
public class AccountViewModel : StorePageViewModel
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    private readonly CustomerService _customers = new();
    private readonly OrderService _orders = new();
    private Order? _selectedOrder;

    private string _loginEmail = string.Empty;
    private string _regFornamn = string.Empty, _regEfternamn = string.Empty, _regEpost = string.Empty, _regTelefon = string.Empty;
    private string _fornamn = string.Empty, _efternamn = string.Empty, _epost = string.Empty, _telefon = string.Empty;

    public override string Title => "Mitt konto";
    public override string Subtitle => "Dina uppgifter och ordrar";

    public ObservableCollection<string> Errors { get; } = new();
    public ObservableCollection<Order> Orders { get; } = new();
    public ObservableCollection<TrackingStep> TrackingSteps { get; } = new();

    public string LoginEmail { get => _loginEmail; set => SetProperty(ref _loginEmail, value); }
    public string RegFornamn { get => _regFornamn; set => SetProperty(ref _regFornamn, value); }
    public string RegEfternamn { get => _regEfternamn; set => SetProperty(ref _regEfternamn, value); }
    public string RegEpost { get => _regEpost; set => SetProperty(ref _regEpost, value); }
    public string RegTelefon { get => _regTelefon; set => SetProperty(ref _regTelefon, value); }
    public string Fornamn { get => _fornamn; set => SetProperty(ref _fornamn, value); }
    public string Efternamn { get => _efternamn; set => SetProperty(ref _efternamn, value); }
    public string Epost { get => _epost; set => SetProperty(ref _epost, value); }
    public string Telefon { get => _telefon; set => SetProperty(ref _telefon, value); }

    public Order? SelectedOrder
    {
        get => _selectedOrder;
        set { if (SetProperty(ref _selectedOrder, value)) BuildTracking(); }
    }

    public bool IsCancelled => SelectedOrder?.Orderstatus == DbValues.StatusAvbruten;
    public int AntalOrdrar => Orders.Count;
    public decimal TotaltKopt => Orders.Where(o => o.Orderstatus != DbValues.StatusAvbruten).Sum(o => o.Summa);

    public ICommand LoginCommand { get; }
    public ICommand RegisterCommand { get; }
    public ICommand SaveProfileCommand { get; }
    public ICommand LogoutCommand { get; }

    public AccountViewModel(CustomerShellViewModel shell) : base(shell)
    {
        LoginCommand = new AsyncRelayCommand(LoginAsync);
        RegisterCommand = new AsyncRelayCommand(RegisterAsync);
        SaveProfileCommand = new AsyncRelayCommand(SaveProfileAsync, () => Shell.IsLoggedIn);
        LogoutCommand = new RelayCommand(Logout, () => Shell.IsLoggedIn);
    }

    public override Task LoadAsync() =>
        Shell.CurrentCustomer is null ? Task.CompletedTask : RunBusyAsync(LoadCustomerDataAsync);

    private async Task LoadCustomerDataAsync()
    {
        var k = Shell.CurrentCustomer!;
        Fornamn = k.Fornamn;
        Efternamn = k.Efternamn;
        Epost = k.Epost;
        Telefon = k.Telefon ?? string.Empty;

        var orders = await _orders.GetForCustomerAsync(k.Id);
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
        SelectedOrder = Orders.FirstOrDefault();
        OnPropertyChanged(nameof(AntalOrdrar));
        OnPropertyChanged(nameof(TotaltKopt));
    }

    private async Task LoginAsync()
    {
        Errors.Clear();
        if (!EmailRegex.IsMatch(LoginEmail.Trim()))
        {
            Errors.Add("Ange en giltig e-postadress.");
            return;
        }

        var kund = await _customers.FindByEmailAsync(LoginEmail);
        if (kund is null)
        {
            Errors.Add("Det finns inget konto med den e-postadressen. Skapa ett konto till höger.");
            return;
        }

        Shell.CurrentCustomer = kund;
        LoginEmail = string.Empty;
        await RunBusyAsync(LoadCustomerDataAsync);
        ShowStatus($"Välkommen tillbaka, {kund.Fornamn}!");
    }

    private async Task RegisterAsync()
    {
        Errors.Clear();
        ValidateCustomer(RegFornamn, RegEfternamn, RegEpost, RegTelefon);
        if (Errors.Count > 0) return;

        var kund = await _customers.RegisterAsync(new CustomerInput(0, RegFornamn, RegEfternamn, RegEpost, RegTelefon));
        Shell.CurrentCustomer = kund;
        RegFornamn = RegEfternamn = RegEpost = RegTelefon = string.Empty;
        await RunBusyAsync(LoadCustomerDataAsync);
        ShowStatus($"Ditt konto skapades. Välkommen, {kund.Fornamn}!");
    }

    private async Task SaveProfileAsync()
    {
        Errors.Clear();
        ValidateCustomer(Fornamn, Efternamn, Epost, Telefon);
        if (Errors.Count > 0) return;

        Shell.CurrentCustomer = await _customers.UpdateAsync(
            new CustomerInput(Shell.CurrentCustomer!.Id, Fornamn, Efternamn, Epost, Telefon));
        ShowStatus("Dina uppgifter sparades.");
    }

    private void Logout()
    {
        Shell.CurrentCustomer = null;
        Orders.Clear();
        SelectedOrder = null;
        Errors.Clear();
        OnPropertyChanged(nameof(AntalOrdrar));
        OnPropertyChanged(nameof(TotaltKopt));
        ShowStatus("Du är utloggad.");
    }

    private void ValidateCustomer(string fornamn, string efternamn, string epost, string telefon)
    {
        if (string.IsNullOrWhiteSpace(fornamn)) Errors.Add("Förnamn måste anges.");
        else if (fornamn.Trim().Length > 100) Errors.Add("Förnamn får vara högst 100 tecken.");
        if (string.IsNullOrWhiteSpace(efternamn)) Errors.Add("Efternamn måste anges.");
        else if (efternamn.Trim().Length > 100) Errors.Add("Efternamn får vara högst 100 tecken.");
        if (!EmailRegex.IsMatch(epost.Trim())) Errors.Add("Ange en giltig e-postadress.");
        if (telefon.Trim().Length > 25) Errors.Add("Telefon får vara högst 25 tecken.");
    }

    private void BuildTracking()
    {
        TrackingSteps.Clear();
        OnPropertyChanged(nameof(IsCancelled));
        if (SelectedOrder is null) return;

        var current = Array.IndexOf(DbValues.SparningsSteg, SelectedOrder.Orderstatus);
        for (var i = 0; i < DbValues.SparningsSteg.Length; i++)
            TrackingSteps.Add(new TrackingStep(DbValues.SparningsSteg[i], current >= 0 && i <= current));
    }
}
