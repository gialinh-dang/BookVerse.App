namespace BookVerse.App.Models;

/// <summary>Tabellen Förlag.</summary>
public class Forlag
{
    public int Id { get; set; }
    public string Namn { get; set; } = string.Empty;
    public string Land { get; set; } = string.Empty;
    public string? Webbplats { get; set; }
    public string? Epost { get; set; }

    public ICollection<Bok> Bocker { get; set; } = new List<Bok>();
}
