namespace BookVerse.App.Models;

/// <summary>Tabellen Anställda (finns sedan Labb 1).</summary>
public class Anstalld
{
    public int Id { get; set; }
    public int? ButikId { get; set; }
    public string Fornamn { get; set; } = string.Empty;
    public string Efternamn { get; set; } = string.Empty;
    public string Befattning { get; set; } = string.Empty;
    public string? Epost { get; set; }

    public Butik? Butik { get; set; }

    public string FullName => $"{Fornamn} {Efternamn}";
}
