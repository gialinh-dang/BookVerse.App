namespace BookVerse.App.Models;

/// <summary>Tabellen Leveranser (högst en leverans per order).</summary>
public class Leverans
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Transportor { get; set; } = string.Empty;
    public string? Sparningsnummer { get; set; }
    public string Leveransadress { get; set; } = string.Empty;
    public string Postnummer { get; set; } = string.Empty;
    public string Stad { get; set; } = string.Empty;
    public string Leveransstatus { get; set; } = DbValues.LeveransForbereds;
    public DateTime? SkickadDatum { get; set; }
    public DateTime? LevereradDatum { get; set; }

    public Order? Order { get; set; }
}
