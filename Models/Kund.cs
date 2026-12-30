using System.ComponentModel.DataAnnotations.Schema;

namespace BookVerse.App.Models;

/// <summary>Tabellen Kunder.</summary>
public class Kund
{
    public int Id { get; set; }
    public string Fornamn { get; set; } = string.Empty;
    public string Efternamn { get; set; } = string.Empty;
    public string Epost { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public DateTime Registreringsdatum { get; set; }

    public ICollection<Order> Ordrar { get; set; } = new List<Order>();

    [NotMapped] public string FullName => $"{Fornamn} {Efternamn}";
}
