namespace BookVerse.App.Models;

/// <summary>
/// Tabellen Personalkonton (ny i Labb 2): inloggning för personal.
/// Lösenordet sparas aldrig i klartext – bara Salt och LosenordHash (SHA-256).
/// </summary>
public class Personalkonto
{
    public int Id { get; set; }
    public int AnstalldId { get; set; }
    public string Kontonamn { get; set; } = string.Empty;
    public byte[] LosenordHash { get; set; } = Array.Empty<byte>();
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public string Roll { get; set; } = DbValues.RollPersonal;
    public bool Aktiv { get; set; } = true;
    public DateTime? SenastInloggad { get; set; }

    public Anstalld? Anstalld { get; set; }
}
