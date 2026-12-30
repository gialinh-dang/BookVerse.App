namespace BookVerse.App.Models;

/// <summary>Tabellen Butiker.</summary>
public class Butik
{
    public int Id { get; set; }
    public string Butiksnamn { get; set; } = string.Empty;
    public string Gatuadress { get; set; } = string.Empty;
    public string Postnummer { get; set; } = string.Empty;
    public string Stad { get; set; } = string.Empty;
    public string Land { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public string Epost { get; set; } = string.Empty;

    public ICollection<LagerSaldo> LagerSaldon { get; set; } = new List<LagerSaldo>();
}
