using System.ComponentModel.DataAnnotations.Schema;

namespace BookVerse.App.Models;

/// <summary>Tabellen Böcker. Primärnyckel: ISBN13 (char(13)).</summary>
public class Bok
{
    public string Isbn13 { get; set; } = string.Empty;
    public string Titel { get; set; } = string.Empty;
    public string Sprak { get; set; } = string.Empty;
    public decimal Pris { get; set; }
    public DateOnly Utgivningsdatum { get; set; }
    public int ForlagId { get; set; }
    public int KategoriId { get; set; }
    public int? AntalSidor { get; set; }
    public string Format { get; set; } = string.Empty;
    public string? Beskrivning { get; set; }

    /// <summary>Länk till bokomslaget. null = inte sökt ännu, tom sträng = inget omslag hittades.</summary>
    public string? CoverImageUrl { get; set; }

    public Forlag? Forlag { get; set; }
    public Kategori? Kategori { get; set; }

    /// <summary>Många-till-många via kopplingstabellen BokFörfattare.</summary>
    public ICollection<Forfattare> Forfattare { get; set; } = new List<Forfattare>();
    public ICollection<LagerSaldo> LagerSaldon { get; set; } = new List<LagerSaldo>();

    [NotMapped]
    public string ForfattareText => string.Join(", ", Forfattare.Select(f => f.FullName));

    [NotMapped]
    public int TotaltILager => LagerSaldon.Sum(l => l.Antal);
}
