using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>Hämtar listor som används i ComboBoxar (butiker, förlag, kategorier, böcker).</summary>
public class LookupService
{
    public async Task<List<Butik>> GetButikerAsync()
    {
        await using var db = new BookVerseContext();
        return await db.Butiker.AsNoTracking().OrderBy(b => b.Butiksnamn).ToListAsync();
    }

    public async Task<List<Forlag>> GetForlagAsync()
    {
        await using var db = new BookVerseContext();
        return await db.Forlag.AsNoTracking().OrderBy(f => f.Namn).ToListAsync();
    }

    public async Task<List<Kategori>> GetKategorierAsync()
    {
        await using var db = new BookVerseContext();
        return await db.Kategorier.AsNoTracking().OrderBy(k => k.Namn).ToListAsync();
    }

    public async Task<List<BookOption>> GetBookOptionsAsync()
    {
        await using var db = new BookVerseContext();
        var rows = await db.Bocker.AsNoTracking()
            .OrderBy(b => b.Titel)
            .Select(b => new
            {
                b.Isbn13,
                b.Titel,
                Authors = b.Forfattare.Select(f => f.Fornamn + " " + f.Efternamn).ToList()
            })
            .ToListAsync();

        return rows.Select(r => new BookOption(r.Isbn13, r.Titel, string.Join(", ", r.Authors))).ToList();
    }
}
