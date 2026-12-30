namespace BookVerse.App.ViewModels;

/// <summary>
/// 2. Bokhantering (VG-kravet i Förslag 1): titlar och författare i två flikar.
/// Återanvänder BooksViewModel och AuthorsViewModel.
/// </summary>
public class BookManagementViewModel : PageViewModel
{
    private int _selectedTabIndex;

    public override string Title => "Bokhantering";
    public override string Subtitle => "Titlar och författare – lägg till, redigera och ta bort";

    public BooksViewModel Books { get; } = new();
    public AuthorsViewModel Authors { get; } = new();

    /// <summary>Byte av flik laddar om fliken, så att t.ex. en ny författare syns direkt i bokformuläret.</summary>
    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (SetProperty(ref _selectedTabIndex, value))
                _ = LoadAsync();
        }
    }

    public override Task LoadAsync() => SelectedTabIndex == 0 ? Books.LoadAsync() : Authors.LoadAsync();
}
