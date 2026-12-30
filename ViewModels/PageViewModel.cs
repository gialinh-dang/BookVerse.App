using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>Basklass för varje sida i appen (Översikt, Lager, Sortiment, Författare).</summary>
public abstract class PageViewModel : ObservableObject
{
    private bool _isBusy;
    private int _busyCount;
    private string _statusMessage = string.Empty;

    public abstract string Title { get; }
    public abstract string Subtitle { get; }

    /// <summary>True medan data laddas – visar en laddningsindikator.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        protected set => SetProperty(ref _isBusy, value);
    }

    /// <summary>Kort bekräftelse som visas i sidans statusrad, t.ex. "Boken sparades".</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        protected set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>Anropas varje gång användaren navigerar till sidan.</summary>
    public abstract Task LoadAsync();

    /// <summary>Kör en databasoperation med laddningsindikator och felhantering.</summary>
    protected async Task RunBusyAsync(Func<Task> action)
    {
        _busyCount++;          // räknare: flera laddningar kan pågå samtidigt
        IsBusy = true;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            DialogService.ShowError(ex);
        }
        finally
        {
            if (--_busyCount == 0) IsBusy = false;
        }
    }

    protected void ShowStatus(string message) =>
        StatusMessage = $"{DateTime.Now:HH:mm}  ·  {message}";
}
