namespace BookVerse.App.Models;

/// <summary>Lättviktigt val i ComboBox när man lägger till en bok i en butik.</summary>
public record BookOption(string Isbn, string Titel, string Forfattare)
{
    public string Display => $"{Titel} — {Forfattare}";
}
