namespace BookVerse.App.Models;

/// <summary>Tabellen Kategorier.</summary>
public class Kategori
{
    public int Id { get; set; }
    public string Namn { get; set; } = string.Empty;
    public string? Beskrivning { get; set; }

    public ICollection<Bok> Bocker { get; set; } = new List<Bok>();
}
