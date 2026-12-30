using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>Den inloggade personalens uppgifter så länge appen är öppen.</summary>
public record StaffSession(int AnstalldId, string Kontonamn, string Namn, string Befattning, string Roll, string? Butik)
{
    public bool IsAdmin => Roll == DbValues.RollAdmin;
}

/// <summary>Inloggning för personal och administratörer (punkt 01).</summary>
public class AuthService
{
    /// <summary>
    /// Loggar in med kontonamn ELLER Personal-ID (Anställda.ID) och lösenord.
    /// Returnerar null om uppgifterna är fel – appen avslöjar inte vilken del som var fel.
    /// </summary>
    public async Task<StaffSession?> LoginAsync(string anvandare, string losenord)
    {
        var input = anvandare.Trim().ToLowerInvariant();

        await using var db = new BookVerseContext();
        var konton = db.Personalkonton
            .Include(p => p.Anstalld!).ThenInclude(a => a.Butik)
            .Where(p => p.Aktiv);

        var konto = int.TryParse(input, out var personalId)
            ? await konton.FirstOrDefaultAsync(p => p.AnstalldId == personalId)
            : await konton.FirstOrDefaultAsync(p => p.Kontonamn == input);

        if (konto?.Anstalld is null || !PasswordHasher.Verify(losenord, konto.Salt, konto.LosenordHash))
            return null;

        konto.SenastInloggad = DateTime.Now;
        await db.SaveChangesAsync();

        return new StaffSession(konto.AnstalldId, konto.Kontonamn, konto.Anstalld.FullName,
                                konto.Anstalld.Befattning, konto.Roll, konto.Anstalld.Butik?.Butiksnamn);
    }
}
