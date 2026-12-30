namespace BookVerse.App.Models;

/// <summary>Tabellen Betalningar.</summary>
public class Betalning
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Betalningsmetod { get; set; } = string.Empty;
    public decimal Belopp { get; set; }
    public DateTime? Betalningsdatum { get; set; }
    public string Betalningsstatus { get; set; } = DbValues.BetalningVantar;
    public string? Referensnummer { get; set; }

    public Order? Order { get; set; }
}
