namespace BookVerse.App.Models;

/// <summary>
/// Tillåtna värden för Böcker.Format.
/// OBS: måste matcha CHECK-villkoret CK_Böcker_Format i databasen (Labb 1).
/// Ändra här om ditt villkor innehåller andra värden.
/// </summary>
public static class BookFormats
{
    public static readonly string[] All = { "Inbunden", "Pocket", "Häftad" };

    public static readonly string[] CommonLanguages =
        { "Svenska", "Engelska", "Norska", "Danska", "Finska", "Tyska", "Franska", "Spanska" };
}
