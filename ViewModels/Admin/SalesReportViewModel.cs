using System.Collections.ObjectModel;
using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>
/// 6. Försäljningsrapport: intäkter per månad och butik, topplista, samt
/// databasvyerna FörsäljningPerKanal och TitlarPerFörfattare från Labb 1.
/// </summary>
public class SalesReportViewModel : PageViewModel
{
    private readonly ReportService _service = new();
    private SalesReport? _report;

    public override string Title => "Försäljningsrapport";
    public override string Subtitle => "Intäkter och bästsäljare – avbrutna ordrar räknas inte med";

    public SalesReport? Report
    {
        get => _report;
        private set => SetProperty(ref _report, value);
    }

    public ObservableCollection<ReportBar> PerManad { get; } = new();
    public ObservableCollection<ReportBar> PerButik { get; } = new();
    public ObservableCollection<TopBook> Topplista { get; } = new();
    public ObservableCollection<ChannelRow> PerKanal { get; } = new();
    public ObservableCollection<AuthorReportRow> PerForfattare { get; } = new();

    public ICommand RefreshCommand { get; }

    public SalesReportViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
    }

    public override Task LoadAsync() => RunBusyAsync(async () =>
    {
        var r = await _service.GetReportAsync();
        Report = r;
        Fill(PerManad, r.PerManad);
        Fill(PerButik, r.PerButik);
        Fill(Topplista, r.Topplista);
        Fill(PerKanal, r.PerKanal);
        Fill(PerForfattare, r.PerForfattare);
    });

    private static void Fill<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var i in items) target.Add(i);
    }
}
