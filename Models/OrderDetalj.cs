using System.ComponentModel.DataAnnotations.Schema;

namespace BookVerse.App.Models;

/// <summary>Tabellen OrderDetaljer. Sammansatt nyckel (OrderID, ISBN).</summary>
public class OrderDetalj
{
    public int OrderId { get; set; }
    public string Isbn { get; set; } = string.Empty;
    public int Antal { get; set; }
    public decimal Styckpris { get; set; }

    public Order? Order { get; set; }
    public Bok? Bok { get; set; }

    [NotMapped] public decimal Radsumma => Antal * Styckpris;
}
