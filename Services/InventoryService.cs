using BookVerse.App.Data;
using BookVerse.App.Models;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>CRUD mot tabellen LagerSaldo (lagersaldo per butik).</summary>
public class InventoryService
{
    public async Task<List<InventoryRow>> GetInventoryAsync(int butikId)
    {
        await using var db = new BookVerseContext();

        var rows = await db.LagerSaldon.AsNoTracking()
            .Where(l => l.ButikId == butikId)
            .OrderBy(l => l.Bok!.Titel)
            .Select(l => new
            {
                l.Isbn,
                l.Bok!.Titel,
                l.Bok.Format,
                l.Bok.Pris,
                l.Antal,
                Authors = l.Bok.Forfattare.Select(f => f.Fornamn + " " + f.Efternamn).ToList()
            })
            .ToListAsync();

        return rows.Select(r => new InventoryRow
        {
            Isbn = r.Isbn,
            Titel = r.Titel,
            Format = r.Format,
            Pris = r.Pris,
            Antal = r.Antal,
            Forfattare = string.Join(", ", r.Authors)
        }).ToList();
    }

    /// <summary>
    /// Lägger till exemplar av en bok i en butik.
    /// Finns boken redan i butiken ökas antalet, annars skapas en ny rad.
    /// Returnerar nytt antal.
    /// </summary>
    public async Task<int> AddToStoreAsync(int butikId, string isbn, int antal)
    {
        if (antal <= 0) throw new ArgumentOutOfRangeException(nameof(antal), "Antal måste vara större än 0.");

        await using var db = new BookVerseContext();
        var saldo = await db.LagerSaldon.FindAsync(butikId, isbn);

        if (saldo is null)
        {
            saldo = new LagerSaldo { ButikId = butikId, Isbn = isbn, Antal = antal };
            db.LagerSaldon.Add(saldo);
        }
        else
        {
            saldo.Antal += antal;
        }

        await db.SaveChangesAsync();
        return saldo.Antal;
    }

    /// <summary>Sätter ett exakt antal (används av +/- och "Ändra antal").</summary>
    public async Task SetQuantityAsync(int butikId, string isbn, int antal)
    {
        if (antal < 0) throw new ArgumentOutOfRangeException(nameof(antal), "Antal kan inte vara negativt.");

        await using var db = new BookVerseContext();
        var saldo = await db.LagerSaldon.FindAsync(butikId, isbn)
                    ?? throw new InvalidOperationException("Boken finns inte längre i butikens lager.");
        saldo.Antal = antal;
        await db.SaveChangesAsync();
    }

    /// <summary>Tar bort boken helt från butikens sortiment (raden i LagerSaldo).</summary>
    public async Task RemoveFromStoreAsync(int butikId, string isbn)
    {
        await using var db = new BookVerseContext();
        var saldo = await db.LagerSaldon.FindAsync(butikId, isbn);
        if (saldo is null) return;

        db.LagerSaldon.Remove(saldo);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Flyttar exemplar mellan två butiker med den lagrade proceduren FlyttaBok från Labb 1.
    /// Proceduren själv kontrollerar saldot och kör allt i en transaktion i databasen.
    /// </summary>
    public async Task TransferAsync(int franButikId, int tillButikId, string isbn, int antal)
    {
        if (franButikId == tillButikId) throw new InvalidOperationException("Välj två olika butiker.");
        if (antal <= 0) throw new InvalidOperationException("Antal måste vara större än 0.");

        await using var db = new BookVerseContext();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC dbo.FlyttaBok {franButikId}, {tillButikId}, {isbn}, {antal}");
    }
}
