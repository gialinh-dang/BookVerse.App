using System.Collections.ObjectModel;

namespace BookVerse.App.ViewModels;

/// <summary>En rad i varukorgen.</summary>
public class CartItem : ObservableObject
{
    private int _antal;

    public required string Isbn { get; init; }
    public required string Titel { get; init; }
    public required string Forfattare { get; init; }
    public decimal Pris { get; init; }

    public int Antal
    {
        get => _antal;
        set { if (SetProperty(ref _antal, value)) OnPropertyChanged(nameof(Summa)); }
    }

    public decimal Summa => Pris * Antal;
}

/// <summary>
/// Varukorgen lever i minnet under sessionen.
/// Den sparas i databasen först när kunden lägger en beställning (Ordrar + OrderDetaljer).
/// </summary>
public class ShoppingCart : ObservableObject
{
    public ObservableCollection<CartItem> Items { get; } = new();
    public int Count => Items.Sum(i => i.Antal);
    public decimal Total => Items.Sum(i => i.Summa);
    public bool IsEmpty => Items.Count == 0;

    public int QuantityOf(string isbn) => Items.FirstOrDefault(i => i.Isbn == isbn)?.Antal ?? 0;

    public void Add(string isbn, string titel, string forfattare, decimal pris, int antal)
    {
        var existing = Items.FirstOrDefault(i => i.Isbn == isbn);
        if (existing is null)
            Items.Add(new CartItem { Isbn = isbn, Titel = titel, Forfattare = forfattare, Pris = pris, Antal = antal });
        else
            existing.Antal += antal;
        Raise();
    }

    public void SetQuantity(CartItem item, int antal)
    {
        if (antal <= 0) Items.Remove(item);
        else item.Antal = antal;
        Raise();
    }

    public void Remove(CartItem item)
    {
        Items.Remove(item);
        Raise();
    }

    public void Clear()
    {
        Items.Clear();
        Raise();
    }

    private void Raise()
    {
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
