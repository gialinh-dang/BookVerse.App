using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>4. Ordrar: lista, filtrera, visa detaljer (rader, betalning, leverans) och ändra status.</summary>
public class OrdersViewModel : PageViewModel
{
    private const string AllStatuses = "Alla statusar";
    private const string AllTypes = "Alla typer";

    private readonly OrderService _service = new();
    private Order? _selectedOrder;
    private string _searchText = string.Empty;
    private string _statusFilter = AllStatuses;
    private string _typFilter = AllTypes;
    private string? _newStatus;

    public override string Title => "Ordrar";
    public override string Subtitle => "Alla ordrar från butikerna och webbutiken";

    public ObservableCollection<Order> Orders { get; } = new();
    public ICollectionView OrdersView { get; }
    public IReadOnlyList<string> StatusOptions { get; } = new[] { AllStatuses }.Concat(DbValues.OrderStatusar).ToList();
    public IReadOnlyList<string> TypOptions { get; } = new[] { AllTypes, DbValues.Online, DbValues.Butik };
    public IReadOnlyList<string> Statuses => DbValues.OrderStatusar;

    public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) Refresh(); } }
    public string StatusFilter { get => _statusFilter; set { if (SetProperty(ref _statusFilter, value ?? AllStatuses)) Refresh(); } }
    public string TypFilter { get => _typFilter; set { if (SetProperty(ref _typFilter, value ?? AllTypes)) Refresh(); } }

    public Order? SelectedOrder
    {
        get => _selectedOrder;
        set
        {
            if (!SetProperty(ref _selectedOrder, value)) return;
            NewStatus = value?.Orderstatus;
            OnPropertyChanged(nameof(CanChangeStatus));
        }
    }

    /// <summary>Slutförda och avbrutna ordrar är låsta.</summary>
    public bool CanChangeStatus => SelectedOrder is not null
        && SelectedOrder.Orderstatus is not (DbValues.StatusSlutford or DbValues.StatusAvbruten);

    public string? NewStatus { get => _newStatus; set => SetProperty(ref _newStatus, value); }

    public int AntalVisade => OrdersView.Cast<object>().Count();
    public decimal SummaVisade => OrdersView.Cast<Order>().Where(o => o.Orderstatus != DbValues.StatusAvbruten).Sum(o => o.Summa);

    public ICommand UpdateStatusCommand { get; }
    public ICommand RefreshCommand { get; }

    public OrdersViewModel()
    {
        OrdersView = CollectionViewSource.GetDefaultView(Orders);
        OrdersView.Filter = Filter;
        UpdateStatusCommand = new AsyncRelayCommand(UpdateStatusAsync,
            () => CanChangeStatus && NewStatus is not null && NewStatus != SelectedOrder!.Orderstatus);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public override Task LoadAsync() => RunBusyAsync(() => LoadOrdersAsync(SelectedOrder?.Id));

    private async Task LoadOrdersAsync(int? selectId)
    {
        var orders = await _service.GetAllAsync();
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
        SelectedOrder = Orders.FirstOrDefault(o => o.Id == selectId);
        Refresh();
    }

    private async Task UpdateStatusAsync()
    {
        if (SelectedOrder is null || NewStatus is null) return;
        var order = SelectedOrder;
        var status = NewStatus;

        var message = $"Ändra status för order #{order.Id} från \"{order.Orderstatus}\" till \"{status}\"?";
        if (status == DbValues.StatusAvbruten)
            message += "\n\nBöckerna läggs tillbaka i butikens lager och en genomförd betalning markeras som återbetald.";
        if (status == DbValues.StatusSkickad)
            message += "\n\nLeveransen får skickat-datum och spårningsnummer.";
        if (!DialogService.Confirm(message, "Ändra orderstatus")) return;

        await _service.UpdateStatusAsync(order.Id, status);
        ShowStatus($"Order #{order.Id} har nu status {status}.");
        await RunBusyAsync(() => LoadOrdersAsync(order.Id));
    }

    private bool Filter(object obj)
    {
        var o = (Order)obj;
        if (StatusFilter != AllStatuses && o.Orderstatus != StatusFilter) return false;
        if (TypFilter != AllTypes && o.Ordertyp != TypFilter) return false;

        var s = SearchText.Trim();
        return s.Length == 0
               || o.Id.ToString() == s.TrimStart('#')
               || o.KundNamn.Contains(s, StringComparison.OrdinalIgnoreCase)
               || (o.Butik?.Butiksnamn.Contains(s, StringComparison.OrdinalIgnoreCase) ?? false);
    }

    private void Refresh()
    {
        OrdersView.Refresh();
        OnPropertyChanged(nameof(AntalVisade));
        OnPropertyChanged(nameof(SummaVisade));
    }
}
