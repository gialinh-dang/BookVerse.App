using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

public record AuthorInput(int Id, string Fornamn, string Efternamn, DateOnly Fodelsedatum, DateOnly? Dodsdatum);

/// <summary>CRUD mot tabellen Författare.</summary>
public class AuthorService
{
    public async Task<List<Forfattare>> GetAllAsync()
    {
        await using var db = new BookVerseContext();
        return await db.Forfattare.AsNoTracking()
            .Include(f => f.Bocker)
            .OrderBy(f => f.Efternamn).ThenBy(f => f.Fornamn)
            .ToListAsync();
    }

    /// <summary>Skapar en ny författare och returnerar dess nya ID.</summary>
    public async Task<int> AddAsync(AuthorInput input)
    {
        await using var db = new BookVerseContext();
        var f = new Forfattare();
        Apply(f, input);
        db.Forfattare.Add(f);
        await db.SaveChangesAsync();
        return f.Id; // ID sätts av databasen (IDENTITY)
    }

    public async Task UpdateAsync(AuthorInput input)
    {
        await using var db = new BookVerseContext();
        var f = await db.Forfattare.FindAsync(input.Id)
                ?? throw new InvalidOperationException("Författaren finns inte längre i databasen.");
        Apply(f, input);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Tar bort en författare. Kopplingarna i BokFörfattare tas bort först,
    /// själva böckerna finns kvar i sortimentet.
    /// </summary>
    public async Task DeleteAsync(int id)
    {
        await using var db = new BookVerseContext();
        var f = await db.Forfattare.Include(x => x.Bocker).FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return;

        f.Bocker.Clear();
        db.Forfattare.Remove(f);
        await db.SaveChangesAsync();
    }

    private static void Apply(Forfattare f, AuthorInput input)
    {
        f.Fornamn = input.Fornamn.Trim();
        f.Efternamn = input.Efternamn.Trim();
        f.Fodelsedatum = input.Fodelsedatum;
        f.Dodsdatum = input.Dodsdatum;
    }
}
