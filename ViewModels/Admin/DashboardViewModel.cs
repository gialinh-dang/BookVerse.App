using System.Collections.ObjectModel;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>1. Översikt: försäljning, ordrar, kunder, lager och senaste ordrar.</summary>
public class DashboardViewModel : PageViewModel
{
    private readonly DashboardService _service = new();
    private DashboardStats? _stats;

    public override string Title => "Översikt";
    public override string Subtitle => "Försäljning och lager i realtid för alla BookVerse-butiker";

    public DashboardStats? Stats
    {
        get => _stats;
        private set => SetProperty(ref _stats, value);
    }

    public ObservableCollection<StoreSummary> Butiker { get; } = new();
    public ObservableCollection<LowStockItem> LagtLager { get; } = new();
    public ObservableCollection<RecentOrder> SenasteOrdrar { get; } = new();

    public ICommand RefreshCommand { get; }

    public DashboardViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var s = await _service.GetStatsAsync();
        Stats = s;
        Fill(Butiker, s.Butiker);
        Fill(LagtLager, s.LagtLager);
        Fill(SenasteOrdrar, s.SenasteOrdrar);
    });

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var i in items) target.Add(i);
    }
}
