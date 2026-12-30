using BookVerse.App.ViewModels;

namespace BookVerse.App.Models;

/// <summary>En rad i lagerlistan för en butik (projektion, inte en tabell).</summary>
public class InventoryRow : ObservableObject
{
    private int _antal;

    public required string Isbn { get; init; }
    public required string Titel { get; init; }
    public required string Forfattare { get; init; }
    public required string Format { get; init; }
    public decimal Pris { get; init; }

    public int Antal
    {
        get => _antal;
        set
        {
            if (SetProperty(ref _antal, value))
            {
                OnPropertyChanged(nameof(Lagervarde));
                OnPropertyChanged(nameof(Status));
            }
        }
    }

    public decimal Lagervarde => Pris * Antal;

    public string Status => Antal switch
    {
        0 => "Slut",
        <= 3 => "Lågt",
        _ => "OK"
    };
}
