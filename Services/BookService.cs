using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>Data som formuläret skickar in när en bok skapas eller uppdateras.</summary>
public record BookInput(
    string Isbn13,
    string Titel,
    string Sprak,
    decimal Pris,
    DateOnly Utgivningsdatum,
    int? AntalSidor,
    string Format,
    int ForlagId,
    int KategoriId,
    string? Beskrivning,
    IReadOnlyCollection<int> ForfattareIds);

/// <summary>Information som visas innan en bok tas bort.</summary>
public record BookDeleteInfo(int ExemplarILager, int AntalButiker, int AntalOrderrader);

/// <summary>CRUD mot tabellen Böcker (inkl. kopplingen BokFörfattare).</summary>
public class BookService
{
    public async Task<List<Bok>> GetAllAsync()
    {
        await using var db = new BookVerseContext();
        return await db.Bocker.AsNoTracking()
            .Include(b => b.Forlag)
            .Include(b => b.Kategori)
            .Include(b => b.Forfattare)
            .Include(b => b.LagerSaldon)
            .AsSplitQuery()
            .OrderBy(b => b.Titel)
            .ToListAsync();
    }

    public async Task<bool> ExistsAsync(string isbn)
    {
        await using var db = new BookVerseContext();
        return await db.Bocker.AnyAsync(b => b.Isbn13 == isbn);
    }

    public async Task AddAsync(BookInput input)
    {
        await using var db = new BookVerseContext();

        var bok = new Bok { Isbn13 = input.Isbn13 };
        Apply(bok, input);
        bok.Forfattare = await db.Forfattare.Where(f => input.ForfattareIds.Contains(f.Id)).ToListAsync();

        db.Bocker.Add(bok);
        await db.SaveChangesAsync();
    }

    public async Task UpdateAsync(BookInput input)
    {
        await using var db = new BookVerseContext();

        var bok = await db.Bocker
                      .Include(b => b.Forfattare)
                      .FirstOrDefaultAsync(b => b.Isbn13 == input.Isbn13)
                  ?? throw new InvalidOperationException("Boken finns inte längre i databasen.");

        Apply(bok, input);

        // Uppdatera författarkopplingarna: ta bort de som inte längre är valda, lägg till nya.
        var selected = input.ForfattareIds.ToHashSet();
        foreach (var f in bok.Forfattare.Where(f => !selected.Contains(f.Id)).ToList())
            bok.Forfattare.Remove(f);

        var existingIds = bok.Forfattare.Select(f => f.Id).ToHashSet();
        var toAdd = selected.Where(id => !existingIds.Contains(id)).ToList();
        if (toAdd.Count > 0)
        {
            var newAuthors = await db.Forfattare.Where(f => toAdd.Contains(f.Id)).ToListAsync();
            foreach (var f in newAuthors) bok.Forfattare.Add(f);
        }

        await db.SaveChangesAsync();
    }

    public async Task<BookDeleteInfo> GetDeleteInfoAsync(string isbn)
    {
        await using var db = new BookVerseContext();

        var lager = await db.LagerSaldon.Where(l => l.Isbn == isbn).ToListAsync();

        // OrderDetaljer är inte mappad som entitet – en enkel räkning räcker.
        var orderRows = await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM OrderDetaljer WHERE ISBN = {isbn}")
            .SingleAsync();

        return new BookDeleteInfo(lager.Sum(l => l.Antal), lager.Count, orderRows);
    }

    /// <summary>
    /// Tar bort en bok. Lagersaldo och författarkopplingar tas bort först.
    /// Böcker som förekommer i ordrar får inte tas bort (orderhistoriken ska finnas kvar).
    /// </summary>
    public async Task DeleteAsync(string isbn)
    {
        var info = await GetDeleteInfoAsync(isbn);
        if (info.AntalOrderrader > 0)
            throw new InvalidOperationException(
                $"Boken finns i {info.AntalOrderrader} orderrad(er) och kan inte tas bort, " +
                "eftersom orderhistoriken måste sparas. Ta istället bort den från butikernas lager.");

        await using var db = new BookVerseContext();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var bok = await db.Bocker
                      .Include(b => b.Forfattare)
                      .Include(b => b.LagerSaldon)
                      .FirstOrDefaultAsync(b => b.Isbn13 == isbn)
                  ?? throw new InvalidOperationException("Boken finns inte längre i databasen.");

        db.LagerSaldon.RemoveRange(bok.LagerSaldon);
        bok.Forfattare.Clear();
        db.Bocker.Remove(bok);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static void Apply(Bok bok, BookInput input)
    {
        bok.Titel = input.Titel.Trim();
        bok.Sprak = input.Sprak.Trim();
        bok.Pris = input.Pris;
        bok.Utgivningsdatum = input.Utgivningsdatum;
        bok.AntalSidor = input.AntalSidor;
        bok.Format = input.Format;
        bok.ForlagId = input.ForlagId;
        bok.KategoriId = input.KategoriId;
        bok.Beskrivning = string.IsNullOrWhiteSpace(input.Beskrivning) ? null : input.Beskrivning.Trim();
    }
}
