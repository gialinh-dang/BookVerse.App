namespace BookVerse.App.Models;

/// <summary>Ett bokkort i kundbutiken (projektion, inte en tabell).</summary>
public record BookCard(string Isbn, string Titel, string Forfattare, string Kategori, string Sprak,
                       string Format, decimal Pris, int ILager, DateOnly Utgiven, string? CoverImageUrl = null)
{
    /// <summary>Riktigt omslag om det finns, annars null – då visas det tecknade reservomslaget.</summary>
    public string? Cover => string.IsNullOrWhiteSpace(CoverImageUrl) ? null : CoverImageUrl;
    public string Omslag => CoverPalette.For(Isbn);
    public string Ornament => CoverPalette.OrnamentFor(Isbn);
    public bool FinnsILager => ILager > 0;
    public string LagerText => ILager switch { 0 => "Slut i lager", <= 3 => $"Få kvar ({ILager} st)", _ => "I lager" };
}

public record CategoryCard(int Id, string Namn, int AntalTitlar);
public record AuthorCard(string Namn, int AntalTitlar);
public record StoreStock(int ButikId, string Butik, string Stad, int Antal);
public record TrackingStep(string Namn, bool Klar);
public record CustomerRow(Kund Kund, int AntalOrdrar, decimal TotaltKopt);

/// <summary>Ger varje bok en fast omslagsfärg och ornament ur Heritage-paletten.</summary>
public static class CoverPalette
{
    private static readonly string[] Colors =
        { "#18392B", "#315343", "#624535", "#703F47", "#304D61", "#91612D", "#3A584F", "#4C4659" };
    private static readonly string[] Ornaments = { "❦", "✦", "❧", "✿", "☾", "✧", "❋", "✣" };

    private static int Hash(string isbn) => isbn.Sum(c => (int)c);
    public static string For(string isbn) => Colors[Hash(isbn) % Colors.Length];
    public static string OrnamentFor(string isbn) => Ornaments[(Hash(isbn) / 3) % Ornaments.Length];
}
