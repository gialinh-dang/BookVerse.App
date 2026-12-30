namespace BookVerse.App.Models;

/// <summary>Tabellen LagerSaldo. Sammansatt primärnyckel: (ButikID, ISBN).</summary>
public class LagerSaldo
{
    public int ButikId { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public int Antal { get; set; }

    public Butik? Butik { get; set; }
    public Bok? Bok { get; set; }
}
