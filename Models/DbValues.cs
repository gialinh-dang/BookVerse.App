namespace BookVerse.App.Models;

/// <summary>
/// Värden som måste matcha CHECK-villkoren i BookVerseDB (Labb 1).
/// Kontrollera vid behov i SSMS: SELECT name, definition FROM sys.check_constraints;
/// </summary>
public static class DbValues
{
    // CK_Ordrar_Ordertyp
    public const string Online = "Online";
    public const string Butik = "Butik";

    // CK_Ordrar_Orderstatus
    public const string StatusSkapad = "Skapad";
    public const string StatusBekraftad = "Bekräftad";
    public const string StatusBehandlas = "Behandlas";
    public const string StatusSkickad = "Skickad";
    public const string StatusSlutford = "Slutförd";
    public const string StatusAvbruten = "Avbruten";

    public static readonly string[] OrderStatusar =
        { StatusSkapad, StatusBekraftad, StatusBehandlas, StatusSkickad, StatusSlutford, StatusAvbruten };

    /// <summary>Stegen som kunden ser i orderspårningen.</summary>
    public static readonly string[] SparningsSteg =
        { StatusSkapad, StatusBekraftad, StatusBehandlas, StatusSkickad, StatusSlutford };

    // CK_Betalningar_Metod (Kontant används bara i butik)
    public const string Kortbetalning = "Kortbetalning";
    public const string Swish = "Swish";
    public const string Klarna = "Klarna";
    public const string Kontant = "Kontant";
    public static readonly string[] OnlineBetalningsmetoder = { Kortbetalning, Swish, Klarna };

    // CK_Betalningar_Status (kontrollerat: Väntande, Genomförd, Misslyckad, Återbetald)
    public const string BetalningVantar = "Väntande";
    public const string BetalningGenomford = "Genomförd";
    public const string BetalningMisslyckad = "Misslyckad";
    public const string BetalningAterbetald = "Återbetald";

    // CK_Leveranser_Status (kontrollerat i BookVerseDB: Förbereds, Skickad, Levererad, Returnerad)
    public const string LeveransForbereds = "Förbereds";
    public const string LeveransSkickad = "Skickad";
    public const string LeveransLevererad = "Levererad";
    public const string LeveransReturnerad = "Returnerad";

    public static readonly string[] Transportorer = { "PostNord", "DHL", "Budbee" };

    // CK_Personalkonton_Roll
    public const string RollPersonal = "Personal";
    public const string RollAdmin = "Administratör";
}
