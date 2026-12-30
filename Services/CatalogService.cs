using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>Läser sortimentet för kundbutiken (endast läsning, async).</summary>
public class CatalogService
{
    /// <summary>Alla böcker med totalt lagersaldo i alla butiker.</summary>
    public async Task<List<BookCard>> GetAllCardsAsync()
    {
        await using var db = new BookVerseContext();
        var rows = await db.Bocker.AsNoTracking()
            .Select(b => new
            {
                b.Isbn13, b.Titel, Kategori = b.Kategori!.Namn, b.Sprak, b.Format, b.Pris, b.Utgivningsdatum,
                b.CoverImageUrl,
                Lager = b.LagerSaldon.Sum(l => (int?)l.Antal) ?? 0,
                Authors = b.Forfattare.Select(f => f.Fornamn + " " + f.Efternamn).ToList()
            })
            .ToListAsync();

        return rows.Select(r => new BookCard(r.Isbn13, r.Titel, string.Join(" & ", r.Authors), r.Kategori,
                                             r.Sprak, r.Format, r.Pris, r.Lager, r.Utgivningsdatum, r.CoverImageUrl))
                   .OrderBy(c => c.Titel)
                   .ToList();
    }

    /// <summary>
    /// Punkt 02: böckerna i EN butik. ILager är butikens eget saldo i LagerSaldo,
    /// så stadssidan visar det verkliga lagret i just den staden.
    /// </summary>
    public async Task<List<BookCard>> GetCardsForStoreAsync(int butikId)
    {
        await using var db = new BookVerseContext();
        var rows = await db.LagerSaldon.AsNoTracking()
            .Where(l => l.ButikId == butikId)
            .Select(l => new
            {
                l.Bok!.Isbn13, l.Bok.Titel, Kategori = l.Bok.Kategori!.Namn, l.Bok.Sprak, l.Bok.Format, l.Bok.Pris,
                l.Bok.Utgivningsdatum, l.Bok.CoverImageUrl, l.Antal,
                Authors = l.Bok.Forfattare.Select(f => f.Fornamn + " " + f.Efternamn).ToList()
            })
            .ToListAsync();

        return rows.Select(r => new BookCard(r.Isbn13, r.Titel, string.Join(" & ", r.Authors), r.Kategori,
                                             r.Sprak, r.Format, r.Pris, r.Antal, r.Utgivningsdatum, r.CoverImageUrl))
                   .OrderBy(c => c.Titel)
                   .ToList();
    }

    public async Task<List<CategoryCard>> GetCategoriesAsync()
    {
        await using var db = new BookVerseContext();
        return await db.Kategorier.AsNoTracking()
            .OrderBy(k => k.Namn)
            .Select(k => new CategoryCard(k.Id, k.Namn, k.Bocker.Count()))
            .ToListAsync();
    }

    public async Task<List<AuthorCard>> GetTopAuthorsAsync(int count)
    {
        await using var db = new BookVerseContext();
        return await db.Forfattare.AsNoTracking()
            .OrderByDescending(f => f.Bocker.Count()).ThenBy(f => f.Efternamn)
            .Take(count)
            .Select(f => new AuthorCard(f.Fornamn + " " + f.Efternamn, f.Bocker.Count()))
            .ToListAsync();
    }

    public async Task<Bok?> GetDetailsAsync(string isbn)
    {
        await using var db = new BookVerseContext();
        return await db.Bocker.AsNoTracking()
            .Include(b => b.Forlag)
            .Include(b => b.Kategori)
            .Include(b => b.Forfattare)
            .Include(b => b.LagerSaldon).ThenInclude(l => l.Butik)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Isbn13 == isbn);
    }
}
