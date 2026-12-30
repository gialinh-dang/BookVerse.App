using System.ComponentModel.DataAnnotations.Schema;

namespace BookVerse.App.Models;

/// <summary>Tabellen Författare.</summary>
public class Forfattare
{
    public int Id { get; set; }
    public string Fornamn { get; set; } = string.Empty;
    public string Efternamn { get; set; } = string.Empty;
    public DateOnly Fodelsedatum { get; set; }
    public DateOnly? Dodsdatum { get; set; }

    public ICollection<Bok> Bocker { get; set; } = new List<Bok>();

    [NotMapped]
    public string FullName => $"{Fornamn} {Efternamn}";

    [NotMapped]
    public int AntalTitlar => Bocker.Count;

    [NotMapped]
    public string TitlarText => string.Join(", ", Bocker.Select(b => b.Titel));
}
