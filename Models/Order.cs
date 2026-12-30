using System.ComponentModel.DataAnnotations.Schema;

namespace BookVerse.App.Models;

/// <summary>Tabellen Ordrar. Ordertyp = Online eller Butik.</summary>
public class Order
{
    public int Id { get; set; }
    public int? KundId { get; set; }
    public int ButikId { get; set; }
    public DateTime Orderdatum { get; set; }
    public string Ordertyp { get; set; } = DbValues.Online;
    public string Orderstatus { get; set; } = DbValues.StatusSkapad;

    public Kund? Kund { get; set; }
    public Butik? Butik { get; set; }
    public Leverans? Leverans { get; set; }
    public ICollection<OrderDetalj> Rader { get; set; } = new List<OrderDetalj>();
    public ICollection<Betalning> Betalningar { get; set; } = new List<Betalning>();

    [NotMapped] public decimal Summa => Rader.Sum(r => r.Antal * r.Styckpris);
    [NotMapped] public int AntalBocker => Rader.Sum(r => r.Antal);
    [NotMapped] public string KundNamn => Kund?.FullName ?? "Butikskund";

    /// <summary>Senaste betalningen (en order kan ha ett misslyckat försök följt av ett lyckat).</summary>
    [NotMapped] public Betalning? Betalning => Betalningar.OrderByDescending(b => b.Id).FirstOrDefault();

    [NotMapped] public string BetalningText =>
        Betalning is null ? "–" : $"{Betalning.Betalningsmetod} · {Betalning.Betalningsstatus}";
}
